using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MegaHubPlus;

// Debrid services (your own paid account): turn a torrent hash into a normal download link on their servers. Nothing is downloaded to your PC by torrent.
static class Debrid
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    static readonly string[] Vid = { ".mkv", ".mp4", ".avi", ".mov", ".m4v", ".webm", ".ts", ".wmv", ".flv" };

    static bool IsVideo(string p) => Vid.Contains(Path.GetExtension(p).ToLowerInvariant());

    static async Task<JsonElement?> Send(HttpRequestMessage r)
    {
        try
        {
            using var resp = await http.SendAsync(r);
            var txt = await resp.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(txt)) return null;
            using var d = JsonDocument.Parse(txt);
            return d.RootElement.Clone();
        }
        catch (Exception ex) { AppLog.Write("debrid: " + ex.Message); return null; }
    }

    static HttpRequestMessage Req(HttpMethod m, string url, string token, Dictionary<string, string>? form = null)
    {
        var r = new HttpRequestMessage(m, url);
        r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (form != null) r.Content = new FormUrlEncodedContent(form);
        return r;
    }

    // ---------------- Real-Debrid
    const string RD = "https://api.real-debrid.com/rest/1.0";

    public static async Task<string?> RdUser(string token)
    {
        var j = await Send(Req(HttpMethod.Get, RD + "/user", token));
        return j != null && j.Value.ValueKind == JsonValueKind.Object && j.Value.TryGetProperty("username", out var u) ? u.GetString() : null;
    }

    public static async Task<(string? url, string note)> RdResolve(string token, string hash, int? fileIdx)
    {
        var add = await Send(Req(HttpMethod.Post, RD + "/torrents/addMagnet", token, new() { ["magnet"] = "magnet:?xt=urn:btih:" + hash }));
        var id = add != null && add.Value.ValueKind == JsonValueKind.Object && add.Value.TryGetProperty("id", out var i) ? i.GetString() : null;
        if (id == null) return (null, "Real-Debrid did not accept it. Check your token and subscription.");
        for (int n = 0; n < 40; n++)
        {
            await Task.Delay(1000);
            var info = await Send(Req(HttpMethod.Get, RD + "/torrents/info/" + id, token));
            if (info == null) continue;
            var status = info.Value.TryGetProperty("status", out var s) ? s.GetString() : "";
            if (status == "waiting_files_selection")
            {
                string pick = "all";
                if (info.Value.TryGetProperty("files", out var fs) && fs.ValueKind == JsonValueKind.Array)
                {
                    var files = fs.EnumerateArray().Select(f => (id: f.GetProperty("id").GetInt32(), path: f.GetProperty("path").GetString() ?? "", bytes: f.GetProperty("bytes").GetInt64())).Where(f => IsVideo(f.path)).ToList();
                    if (fileIdx != null && fileIdx.Value + 1 <= (fs.GetArrayLength())) pick = (fileIdx.Value + 1).ToString();
                    else if (files.Count > 0) pick = files.OrderByDescending(f => f.bytes).First().id.ToString();
                }
                await Send(Req(HttpMethod.Post, RD + "/torrents/selectFiles/" + id, token, new() { ["files"] = pick }));
            }
            else if (status == "downloaded")
            {
                var link = info.Value.TryGetProperty("links", out var ls) && ls.GetArrayLength() > 0 ? ls[0].GetString() : null;
                if (link == null) return (null, "Real-Debrid had no link for it.");
                var un = await Send(Req(HttpMethod.Post, RD + "/unrestrict/link", token, new() { ["link"] = link }));
                var dl = un != null && un.Value.TryGetProperty("download", out var d) ? d.GetString() : null;
                return dl != null ? (dl, "") : (null, "Real-Debrid could not make a link.");
            }
            else if (status is "magnet_error" or "error" or "virus" or "dead") return (null, "Real-Debrid says this one cannot be used (" + status + ").");
        }
        return (null, "Not ready yet. Real-Debrid is still working on it (it was not already cached). Try again in a few minutes.");
    }

    // ---------------- TorBox
    const string TB = "https://api.torbox.app/v1/api";

    public static async Task<string?> TbUser(string token)
    {
        var j = await Send(Req(HttpMethod.Get, TB + "/user/me", token));
        if (j != null && j.Value.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object)
            return d.TryGetProperty("email", out var e) ? e.GetString() : "account";
        return null;
    }

    public static async Task<(string? url, string note)> TbResolve(string token, string hash, int? fileIdx)
    {
        var cached = await Send(Req(HttpMethod.Get, TB + "/torrents/checkcached?format=list&hash=" + hash, token));
        bool isCached = cached != null && cached.Value.TryGetProperty("data", out var cd) && cd.ValueKind == JsonValueKind.Array && cd.GetArrayLength() > 0;
        var r = Req(HttpMethod.Post, TB + "/torrents/createtorrent", token);
        r.Content = new MultipartFormDataContent { { new StringContent("magnet:?xt=urn:btih:" + hash), "magnet" } };
        var created = await Send(r);
        long tid = 0;
        if (created != null && created.Value.TryGetProperty("data", out var cdata) && cdata.ValueKind == JsonValueKind.Object && cdata.TryGetProperty("torrent_id", out var t) && t.ValueKind == JsonValueKind.Number) tid = t.GetInt64();
        if (tid == 0) return (null, "TorBox did not accept it. Check your key and plan.");
        for (int n = 0; n < (isCached ? 15 : 3); n++)
        {
            await Task.Delay(1500);
            var my = await Send(Req(HttpMethod.Get, TB + "/torrents/mylist?id=" + tid, token));
            if (my == null || !my.Value.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) continue;
            if (!data.TryGetProperty("files", out var fs) || fs.ValueKind != JsonValueKind.Array || fs.GetArrayLength() == 0) continue;
            var files = fs.EnumerateArray().Select(f => (id: f.GetProperty("id").GetInt64(), name: f.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "", size: f.TryGetProperty("size", out var sz) && sz.ValueKind == JsonValueKind.Number ? sz.GetInt64() : 0)).ToList();
            var vids = files.Where(f => IsVideo(f.name)).ToList();
            long fid = fileIdx != null && fileIdx.Value < files.Count ? files[fileIdx.Value].id : (vids.Count > 0 ? vids.OrderByDescending(f => f.size).First().id : files[0].id);
            var dl = await Send(Req(HttpMethod.Get, $"{TB}/torrents/requestdl?token={Uri.EscapeDataString(token)}&torrent_id={tid}&file_id={fid}&redirect=false", token));
            var url = dl != null && dl.Value.TryGetProperty("data", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;
            if (url != null) return (url, "");
        }
        return (null, "Not ready yet. TorBox is still working on it (it was not already cached). Try again in a few minutes.");
    }

    // ---------------- AllDebrid
    const string AD = "https://api.alldebrid.com";
    static string Q(string k) => "agent=MegaHubPlus&apikey=" + Uri.EscapeDataString(k);
    static string? S(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Ok(JsonElement? j) => j != null && S(j.Value, "status") == "success";

    public static async Task<string?> AdUser(string key)
    {
        var j = await Send(new HttpRequestMessage(HttpMethod.Get, $"{AD}/v4/user?{Q(key)}"));
        if (!Ok(j)) return null;
        return j!.Value.TryGetProperty("data", out var d) && d.TryGetProperty("user", out var u) ? S(u, "username") ?? "account" : "account";
    }

    public static async Task<(string? url, string note)> AdResolve(string key, string hash, int? fileIdx)
    {
        var up = await Send(new HttpRequestMessage(HttpMethod.Get, $"{AD}/v4/magnet/upload?{Q(key)}&magnets[]={Uri.EscapeDataString("magnet:?xt=urn:btih:" + hash)}"));
        if (!Ok(up)) return (null, "AllDebrid did not accept that. Check your key and plan.");
        long id = 0;
        try { id = up!.Value.GetProperty("data").GetProperty("magnets")[0].GetProperty("id").GetInt64(); } catch { return (null, "AllDebrid gave an answer I could not read."); }
        for (int i = 0; i < 12; i++)
        {
            var st = await Send(new HttpRequestMessage(HttpMethod.Get, $"{AD}/v4.1/magnet/status?{Q(key)}&id={id}"));
            if (Ok(st) && st!.Value.TryGetProperty("data", out var d) && d.TryGetProperty("magnets", out var mg))
            {
                var m = mg.ValueKind == JsonValueKind.Array && mg.GetArrayLength() > 0 ? mg[0] : mg;
                if (m.ValueKind == JsonValueKind.Object && m.TryGetProperty("statusCode", out var sc) && sc.ValueKind == JsonValueKind.Number && sc.GetInt32() == 4 && m.TryGetProperty("links", out var ls) && ls.ValueKind == JsonValueKind.Array)
                {
                    string? best = null; long bestSize = -1; int n = 0;
                    foreach (var l in ls.EnumerateArray())
                    {
                        var name = S(l, "filename") ?? ""; var link = S(l, "link"); long size = l.TryGetProperty("size", out var sz) && sz.ValueKind == JsonValueKind.Number ? sz.GetInt64() : 0;
                        if (link == null || !IsVideo(name)) { n++; continue; }
                        if (fileIdx != null && n == fileIdx) { best = link; break; }
                        if (size > bestSize) { best = link; bestSize = size; }
                        n++;
                    }
                    if (best == null) return (null, "No video file found in that torrent.");
                    var un = await Send(new HttpRequestMessage(HttpMethod.Get, $"{AD}/v4/link/unlock?{Q(key)}&link={Uri.EscapeDataString(best)}"));
                    var final = Ok(un) && un!.Value.TryGetProperty("data", out var ud) ? S(ud, "link") : null;
                    return final == null ? (null, "AllDebrid could not unlock the file.") : (final, "");
                }
            }
            await Task.Delay(2000);
        }
        return (null, "AllDebrid is still preparing it. Try again in a minute.");
    }

    // ---------------- Premiumize (cached files only)
    const string PM = "https://www.premiumize.me/api";

    public static async Task<string?> PmUser(string key)
    {
        var j = await Send(new HttpRequestMessage(HttpMethod.Get, $"{PM}/account/info?apikey={Uri.EscapeDataString(key)}"));
        return Ok(j) ? (S(j!.Value, "customer_id") ?? "account") : null;
    }

    public static async Task<(string? url, string note)> PmResolve(string key, string hash, int? fileIdx)
    {
        var r = new HttpRequestMessage(HttpMethod.Post, $"{PM}/transfer/directdl") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["apikey"] = key, ["src"] = "magnet:?xt=urn:btih:" + hash }) };
        var j = await Send(r);
        if (!Ok(j) || !j!.Value.TryGetProperty("content", out var c) || c.ValueKind != JsonValueKind.Array) return (null, "Premiumize does not have this one cached.");
        string? best = null; long bestSize = -1; int n = 0;
        foreach (var f in c.EnumerateArray())
        {
            var name = S(f, "path") ?? ""; var link = S(f, "stream_link") ?? S(f, "link"); long size = f.TryGetProperty("size", out var sz) && sz.ValueKind == JsonValueKind.Number ? sz.GetInt64() : 0;
            if (link == null || !IsVideo(name)) { n++; continue; }
            if (fileIdx != null && n == fileIdx) { best = link; break; }
            if (size > bestSize) { best = link; bestSize = size; }
            n++;
        }
        return best == null ? (null, "No video file found.") : (best, "");
    }
}
