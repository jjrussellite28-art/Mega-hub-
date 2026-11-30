using System.Diagnostics;
using System.Text.Json;

namespace MegaHubPlus;

public record YtItem(string Id, string Title, string Channel, string? Thumb, double Duration)
{
    public string Url => "https://www.youtube.com/watch?v=" + Id;
    public string Length => Duration <= 0 ? "" : (Duration >= 3600 ? $"{(int)(Duration / 3600)}:{(int)(Duration % 3600 / 60):00}:{(int)(Duration % 60):00}" : $"{(int)(Duration / 60)}:{(int)(Duration % 60):00}");
}

// yt-dlp (free, Unlicense) finds YouTube videos; mpv plays them. No account needed, nothing is downloaded to disk.
static class YtDlp
{
    public static string Exe => Path.Combine(Mpv.Dir, "yt-dlp.exe");
    public static bool Available => File.Exists(Exe);
    public static int Quality = 1080;
    public static bool Safe;   // family-friendly: skip age-restricted videos
    public static string Js => Path.Combine(Mpv.Dir, "qjs.exe");

    // options handed to mpv so it can open YouTube links
    public static string[] MpvArgs()
    {
        var l = new List<string> { "--ytdl=yes", "--script-opts=ytdl_hook-ytdl_path=" + Exe };
        var raw = new List<string>();
        if (File.Exists(Js)) raw.Add("js-runtimes=quickjs:" + Js.Replace("\\", "/"));
        if (Safe) raw.Add("age-limit=12");
        if (raw.Count > 0) l.Add("--ytdl-raw-options=" + string.Join(",", raw));
        return l.ToArray();
    }

    public static async Task<List<YtItem>> Search(string query, int count = 24, bool music = false)
    {
        if (music)
        {
            var m = await Search2("https://music.youtube.com/search?q=" + Uri.EscapeDataString(query) + "#songs", count, true);
            if (m.Count > 0) return m;
        }
        return await Search2("ytsearch" + count + ":" + query, count, false);
    }

    // top comments of a video (read only)
    public static async Task<List<(string who, int likes, string text)>> Comments(string url, int count = 40)
    {
        var res = new List<(string, int, string)>();
        if (!Available) return res;
        try
        {
            var psi = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
            foreach (var a in new[] { "-J", "--skip-download", "--write-comments", "--no-warnings", "--extractor-args", "youtube:max_comments=" + count + "," + count + ",0,0" }) psi.ArgumentList.Add(a);
            if (File.Exists(Js)) { psi.ArgumentList.Add("--js-runtimes"); psi.ArgumentList.Add("quickjs:" + Js); }
            psi.ArgumentList.Add(url);
            using var p = Process.Start(psi)!;
            var outTask = p.StandardOutput.ReadToEndAsync(); _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(60000)) { try { p.Kill(true); } catch { } return res; }
            using var d = JsonDocument.Parse(await outTask);
            if (!d.RootElement.TryGetProperty("comments", out var cs)) return res;
            foreach (var c in cs.EnumerateArray())
                res.Add((c.TryGetProperty("author", out var a) ? a.GetString() ?? "" : "", c.TryGetProperty("like_count", out var l) && l.ValueKind == JsonValueKind.Number ? l.GetInt32() : 0, c.TryGetProperty("text", out var t) ? t.GetString() ?? "" : ""));
        }
        catch (Exception ex) { AppLog.Write("yt comments: " + ex.Message); }
        return res;
    }

    // search with a YouTube filter code (the sp= part of a results link): length, upload date, sort order
    public static Task<List<YtItem>> SearchFiltered(string query, string sp, int count = 24) =>
        Search2("https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(query) + "&sp=" + sp, count, true);

    // a channel or playlist link: its videos
    public static Task<List<YtItem>> Listing(string url, int count = 40)
    {
        if (url.Contains("youtube.com/") && !url.Contains("/playlist") && !url.Contains("/watch") && !url.TrimEnd('/').EndsWith("/videos")) url = url.TrimEnd('/') + "/videos";
        return Search2(url, count, true);
    }

    static async Task<List<YtItem>> Search2(string target, int count, bool isUrl)
    {
        var list = new List<YtItem>();
        if (!Available) return list;
        try
        {
            var psi = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
            foreach (var a in new[] { "--flat-playlist", "-J", "--no-warnings" }) psi.ArgumentList.Add(a);
            if (File.Exists(Js)) { psi.ArgumentList.Add("--js-runtimes"); psi.ArgumentList.Add("quickjs:" + Js); }
            if (Safe) { psi.ArgumentList.Add("--age-limit"); psi.ArgumentList.Add("12"); }
            if (isUrl) { psi.ArgumentList.Add("--playlist-end"); psi.ArgumentList.Add(count.ToString()); }
            psi.ArgumentList.Add(target);
            using var p = Process.Start(psi)!;
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(40000)) { try { p.Kill(true); } catch { } return list; }
            var json = await outTask;
            if (string.IsNullOrWhiteSpace(json)) { AppLog.Write("yt-dlp: " + (await errTask).Trim()); return list; }
            using var d = JsonDocument.Parse(json);
            if (!d.RootElement.TryGetProperty("entries", out var es)) return list;
            foreach (var e in es.EnumerateArray())
            {
                string? id = e.TryGetProperty("id", out var i) ? i.GetString() : null;
                if (id == null) continue;
                string title = e.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                string ch = e.TryGetProperty("channel", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString()! : (e.TryGetProperty("uploader", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString()! : "");
                double dur = e.TryGetProperty("duration", out var du) && du.ValueKind == JsonValueKind.Number ? du.GetDouble() : 0;
                string? th = null;
                if (e.TryGetProperty("thumbnails", out var ths) && ths.ValueKind == JsonValueKind.Array && ths.GetArrayLength() > 0)
                    th = ths[ths.GetArrayLength() - 1].TryGetProperty("url", out var tu) ? tu.GetString() : null;
                list.Add(new YtItem(id, title, ch, $"https://i.ytimg.com/vi/{id}/mqdefault.jpg", dur));
            }
        }
        catch (Exception ex) { AppLog.Write("yt search: " + ex.Message); }
        return list;
    }
}
