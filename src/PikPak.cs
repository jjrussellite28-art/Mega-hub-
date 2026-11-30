using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// PikPak (your own account). EXPERIMENTAL: PikPak has no official sign-in for third-party apps, so this signs in
// the way PikPak's own web app does. The steps were learned from the open-source rclone PikPak backend (MIT licence,
// https://github.com/rclone/rclone) and written fresh here. It may stop working if PikPak changes anything.
static class PikPak
{
    const string ClientId = "YUMx5nI8ZU8Ap8pm", ClientVersion = "2.0.0", Package = "mypikpak.com";
    const string Api = "https://api-drive.mypikpak.com", User = "https://user.mypikpak.com";
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    static readonly string[] Salts =
    {
        "C9qPpZLN8ucRTaTiUMWYS9cQvWOE", "+r6CQVxjzJV6LCV", "F", "pFJRC", "9WXYIDGrwTCz2OiVlgZa90qpECPD6olt", "/750aCr4lm/Sly/c", "RB+DT/gZCrbV", "",
        "CyLsf7hdkIRxRm215hl", "7xHvLi2tOYP0Y92b", "ZGTXXxu8E/MIWaEDB+Sm/", "1UI3", "E7fP5Pfijd+7K+t6Tg/NhuLq0eEUVChpJSkrKxpO", "ihtqpG6FMt65+Xk+tWUH2", "NhXXU9rg4XXdzo7u5o",
    };
    static readonly string[] Vid = { ".mkv", ".mp4", ".avi", ".mov", ".m4v", ".webm", ".ts", ".wmv" };

    static string Md5(string t) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(t))).ToLowerInvariant();
    static string NewDevice() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    static string? Str(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static HttpRequestMessage Req(HttpMethod m, string url, string device, string? captcha, string? bearer, HttpContent? body)
    {
        var r = new HttpRequestMessage(m, url) { Content = body };
        r.Headers.TryAddWithoutValidation("Referer", "https://mypikpak.com/");
        r.Headers.TryAddWithoutValidation("x-client-id", ClientId);
        r.Headers.TryAddWithoutValidation("x-client-version", ClientVersion);
        r.Headers.TryAddWithoutValidation("x-device-id", device);
        if (captcha != null) r.Headers.TryAddWithoutValidation("x-captcha-token", captcha);
        if (bearer != null) r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return r;
    }

    static StringContent Json(object o) => new(JsonSerializer.Serialize(o), Encoding.UTF8, "application/json");

    // PikPak wants a short-lived "captcha token" for each kind of call
    static async Task<string?> Captcha(string device, string action, string? userName)
    {
        object meta;
        if (action == "POST:/v1/auth/signin") meta = new { username = userName };
        else
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            var str = ClientId + ClientVersion + Package + device + ts;
            foreach (var salt in Salts) str = Md5(str + salt);
            meta = new { captcha_sign = "1." + str, timestamp = ts, client_version = ClientVersion, package_name = Package };
        }
        try
        {
            using var resp = await http.SendAsync(Req(HttpMethod.Post, User + "/v1/shield/captcha/init", device, null, null, Json(new { action, client_id = ClientId, device_id = device, meta })));
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return Str(d.RootElement, "captcha_token");
        }
        catch (Exception ex) { AppLog.Write("pikpak captcha: " + ex.Message); return null; }
    }

    public static async Task<string?> Login(AppSettings s, string email, string pass)
    {
        var device = NewDevice();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var cap = await Captcha(device, "POST:/v1/auth/signin", email);
            if (cap == null) return null;
            try
            {
                using var resp = await http.SendAsync(Req(HttpMethod.Post, User + "/v1/auth/signin", device, cap, null, Json(new { username = email, password = pass, client_id = ClientId })));
                var txt = await resp.Content.ReadAsStringAsync();
                using var d = JsonDocument.Parse(txt);
                var access = Str(d.RootElement, "access_token");
                if (access != null)
                {
                    s.PpDevice = device; s.PpToken = access; s.PpRefresh = Str(d.RootElement, "refresh_token"); s.PpUser = email; s.Save();
                    return email;
                }
                AppLog.Write("pikpak login: " + txt.Substring(0, Math.Min(300, txt.Length)));
            }
            catch (Exception ex) { AppLog.Write("pikpak login: " + ex.Message); }
        }
        return null;
    }

    static async Task<bool> Refresh(AppSettings s)
    {
        if (string.IsNullOrEmpty(s.PpRefresh)) return false;
        try
        {
            var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "refresh_token", ["refresh_token"] = s.PpRefresh!, ["client_id"] = ClientId });
            using var resp = await http.SendAsync(Req(HttpMethod.Post, User + "/v1/auth/token", s.PpDevice ?? "", null, null, form));
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var a = Str(d.RootElement, "access_token"); if (a == null) return false;
            s.PpToken = a; s.PpRefresh = Str(d.RootElement, "refresh_token") ?? s.PpRefresh; s.Save();
            return true;
        }
        catch { return false; }
    }

    // path includes the query, for example /drive/v1/files?parent_id=abc
    static async Task<JsonElement?> Call(AppSettings s, HttpMethod m, string pathAndQuery, object? body = null)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var path = pathAndQuery.Split('?')[0];
            var cap = await Captcha(s.PpDevice ?? "", m.Method + ":" + path, null);
            if (cap == null) return null;
            try
            {
                using var resp = await http.SendAsync(Req(m, Api + pathAndQuery, s.PpDevice ?? "", cap, s.PpToken, body == null ? null : Json(body)));
                var txt = await resp.Content.ReadAsStringAsync();
                using var d = JsonDocument.Parse(txt);
                var root = d.RootElement.Clone();
                if (root.TryGetProperty("error", out _) && attempt == 0 && await Refresh(s)) continue;
                return root;
            }
            catch (Exception ex) { AppLog.Write("pikpak call: " + ex.Message); return null; }
        }
        return null;
    }

    public static async Task<(string? url, string note)> Resolve(AppSettings s, string hash)
    {
        if (string.IsNullOrEmpty(s.PpToken)) return (null, "PikPak is not connected.");
        var magnet = "magnet:?xt=urn:btih:" + hash;
        var add = await Call(s, HttpMethod.Post, "/drive/v1/files", new { kind = "drive#file", upload_type = "UPLOAD_TYPE_URL", url = new { url = magnet }, folder_type = "DOWNLOAD" });
        if (add == null) return (null, "PikPak did not answer. Sign in again in Media > Connections.");
        string? id = null;
        if (add.Value.TryGetProperty("task", out var task)) id = Str(task, "file_id");
        if (id == null && add.Value.TryGetProperty("file", out var f0)) id = Str(f0, "id");
        if (id == null) return (null, "PikPak did not accept that. Sign in again, or the link is not allowed.");
        for (int i = 0; i < 25; i++)
        {
            var info = await Call(s, HttpMethod.Get, "/drive/v1/files/" + id);
            if (info != null)
            {
                var kind = Str(info.Value, "kind");
                if (kind == "drive#folder")
                {
                    var q = "/drive/v1/files?thumbnail_size=SIZE_MEDIUM&limit=100&with_audit=true&parent_id=" + id + "&filters=" + Uri.EscapeDataString("{\"trashed\":{\"eq\":false},\"phase\":{\"eq\":\"PHASE_TYPE_COMPLETE\"}}");
                    var list = await Call(s, HttpMethod.Get, q);
                    if (list != null && list.Value.TryGetProperty("files", out var fs) && fs.ValueKind == JsonValueKind.Array)
                    {
                        string? bestId = null; long best = -1;
                        foreach (var f in fs.EnumerateArray())
                        {
                            var name = Str(f, "name") ?? ""; if (!Vid.Contains(Path.GetExtension(name).ToLowerInvariant())) continue;
                            long size = long.TryParse(Str(f, "size"), out var sz) ? sz : 0;
                            if (size > best) { best = size; bestId = Str(f, "id"); }
                        }
                        if (bestId != null) { id = bestId; continue; }
                    }
                }
                else if (Str(info.Value, "phase") == "PHASE_TYPE_COMPLETE")
                {
                    var link = Str(info.Value, "web_content_link");
                    if (link == null && info.Value.TryGetProperty("links", out var ls) && ls.TryGetProperty("application/octet-stream", out var oc)) link = Str(oc, "url");
                    return link == null ? (null, "PikPak had no playable link for that file.") : (link, "");
                }
            }
            await Task.Delay(2500);
        }
        return (null, "PikPak is still fetching it. It is saved in your PikPak, try again in a minute.");
    }
}
