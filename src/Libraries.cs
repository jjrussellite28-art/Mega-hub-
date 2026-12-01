using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace MegaHubPlus;

public record LibItem(string Id, string Name, string Kind, string? Image, string Note, string? Url = null);

// Jellyfin / Emby: your own media server.
static class Jellyfin
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    const string Auth = "MediaBrowser Client=\"Mega Hub Plus\", Device=\"PC\", DeviceId=\"megahubplus\", Version=\"1.0\"";

    static string? Str(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static async Task<(string token, string userId)?> Login(string baseUrl, string user, string pass)
    {
        try
        {
            var r = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + "/Users/AuthenticateByName");
            r.Headers.TryAddWithoutValidation("X-Emby-Authorization", Auth);
            r.Content = new StringContent(JsonSerializer.Serialize(new { Username = user, Pw = pass }), Encoding.UTF8, "application/json");
            using var resp = await http.SendAsync(r);
            if (!resp.IsSuccessStatusCode) return null;
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var tok = Str(d.RootElement, "AccessToken");
            var uid = d.RootElement.TryGetProperty("User", out var u) ? Str(u, "Id") : null;
            return tok != null && uid != null ? (tok, uid) : null;
        }
        catch (Exception ex) { AppLog.Write("jellyfin login: " + ex.Message); return null; }
    }

    static async Task<JsonElement?> Get(AppSettings s, string path)
    {
        try
        {
            var r = new HttpRequestMessage(HttpMethod.Get, s.JfUrl + path);
            r.Headers.TryAddWithoutValidation("X-Emby-Authorization", Auth + ", Token=\"" + s.JfToken + "\"");
            using var resp = await http.SendAsync(r);
            if (!resp.IsSuccessStatusCode) return null;
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return d.RootElement.Clone();
        }
        catch (Exception ex) { AppLog.Write("jellyfin: " + ex.Message); return null; }
    }

    static List<LibItem> Parse(AppSettings s, JsonElement? j)
    {
        var list = new List<LibItem>();
        if (j != null && j.Value.TryGetProperty("Items", out var items) && items.ValueKind == JsonValueKind.Array)
            foreach (var it in items.EnumerateArray())
            {
                var id = Str(it, "Id"); var name = Str(it, "Name"); var type = Str(it, "Type") ?? "";
                if (id == null || name == null) continue;
                string note = type == "Episode" && it.TryGetProperty("IndexNumber", out var n) && n.ValueKind == JsonValueKind.Number ? "Episode " + n.GetInt32() : (it.TryGetProperty("ProductionYear", out var y) && y.ValueKind == JsonValueKind.Number ? y.GetInt32().ToString() : type);
                list.Add(new LibItem(id, name, type, $"{s.JfUrl}/Items/{id}/Images/Primary?maxWidth=320", note));
            }
        return list;
    }

    public static async Task<List<LibItem>> Library(AppSettings s) =>
        Parse(s, await Get(s, $"/Users/{s.JfUser}/Items?IncludeItemTypes=Movie,Series&Recursive=true&SortBy=SortName&Limit=300&Fields=ProductionYear"));

    public static async Task<List<LibItem>> Episodes(AppSettings s, string seriesId) =>
        Parse(s, await Get(s, $"/Shows/{seriesId}/Episodes?userId={s.JfUser}"));

    public static string StreamUrl(AppSettings s, string id) => $"{s.JfUrl}/Videos/{id}/stream?static=true&api_key={s.JfToken}";
}

// WebDAV: a folder on a server you own (NAS, cloud drive that offers WebDAV).
static class Dav
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    static readonly string[] Vid = { ".mkv", ".mp4", ".avi", ".mov", ".m4v", ".webm", ".ts", ".wmv" };

    public static string? Header(AppSettings s) => string.IsNullOrEmpty(s.DavUser) ? null : "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(s.DavUser + ":" + s.DavPass));

    public static async Task<List<LibItem>> List(AppSettings s, string url)
    {
        var res = new List<LibItem>();
        try
        {
            var r = new HttpRequestMessage(new HttpMethod("PROPFIND"), url);
            r.Headers.Add("Depth", "1");
            var h = Header(s); if (h != null) r.Headers.TryAddWithoutValidation("Authorization", h);
            r.Content = new StringContent("<?xml version=\"1.0\"?><d:propfind xmlns:d=\"DAV:\"><d:prop><d:resourcetype/><d:getcontentlength/></d:prop></d:propfind>", Encoding.UTF8, "application/xml");
            using var resp = await http.SendAsync(r);
            if (!resp.IsSuccessStatusCode) return res;
            var doc = XDocument.Parse(await resp.Content.ReadAsStringAsync());
            XNamespace d = "DAV:";
            var baseUri = new Uri(url);
            bool first = true;
            foreach (var e in doc.Descendants(d + "response"))
            {
                var href = e.Element(d + "href")?.Value; if (href == null) continue;
                if (first) { first = false; continue; }
                var abs = new Uri(baseUri, href).ToString();
                bool dir = e.Descendants(d + "collection").Any();
                var name = Uri.UnescapeDataString(abs.TrimEnd('/').Split('/').Last());
                if (dir) res.Add(new LibItem(abs, name, "Folder", null, "Folder", abs));
                else if (Vid.Contains(Path.GetExtension(name).ToLowerInvariant())) res.Add(new LibItem(abs, name, "Video", null, "Video", abs));
            }
        }
        catch (Exception ex) { AppLog.Write("webdav: " + ex.Message); }
        return res.OrderBy(x => x.Kind != "Folder").ThenBy(x => x.Name).ToList();
    }
}

// Live TV from an M3U playlist link you provide.
static class Iptv
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(60) };

    public static async Task<List<LibItem>> Load(string url)
    {
        var res = new List<LibItem>();
        try
        {
            var txt = await http.GetStringAsync(url);
            string? name = null, logo = null, group = null;
            foreach (var raw in txt.Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith("#EXTINF"))
                {
                    var comma = line.LastIndexOf(',');
                    name = comma >= 0 ? line.Substring(comma + 1).Trim() : "Channel";
                    logo = Attr(line, "tvg-logo"); group = Attr(line, "group-title");
                }
                else if (line.Length > 0 && !line.StartsWith("#") && name != null)
                {
                    res.Add(new LibItem(line, name, "Channel", logo, group ?? "", line));
                    name = null;
                }
            }
        }
        catch (Exception ex) { AppLog.Write("iptv: " + ex.Message); }
        return res;
    }

    static string? Attr(string line, string key)
    {
        int i = line.IndexOf(key + "=\"", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        i += key.Length + 2; int j = line.IndexOf('"', i);
        return j > i ? line.Substring(i, j - i) : null;
    }
}

// TMDB (your own free key): studios and networks for a title.
static class Tmdb
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };

    static async Task<JsonElement?> Get(string url)
    {
        try { using var d = JsonDocument.Parse(await http.GetStringAsync(url)); return d.RootElement.Clone(); }
        catch { return null; }
    }

    // the movie or show lists from TMDB (your own key). Each title is looked up for its IMDb id so streams still work.
    public static async Task<List<Meta>> Catalog(string key, string type, string search)
    {
        var res = new List<Meta>();
        var k = Uri.EscapeDataString(key);
        string kind = type == "series" ? "tv" : "movie";
        var url = search.Length == 0 ? $"https://api.themoviedb.org/3/{kind}/popular?api_key={k}" : $"https://api.themoviedb.org/3/search/{kind}?api_key={k}&query={Uri.EscapeDataString(search)}";
        var j = await Get(url);
        if (j == null || !j.Value.TryGetProperty("results", out var rs) || rs.ValueKind != JsonValueKind.Array) return res;
        var tasks = rs.EnumerateArray().Take(20).Select(async r =>
        {
            var id = r.GetProperty("id").GetInt64();
            var name = (r.TryGetProperty("title", out var t1) ? t1.GetString() : null) ?? (r.TryGetProperty("name", out var t2) ? t2.GetString() : null) ?? "";
            var date = (r.TryGetProperty("release_date", out var d1) ? d1.GetString() : null) ?? (r.TryGetProperty("first_air_date", out var d2) ? d2.GetString() : null) ?? "";
            var poster = r.TryGetProperty("poster_path", out var pp) && pp.ValueKind == JsonValueKind.String ? "https://image.tmdb.org/t/p/w342" + pp.GetString() : null;
            var back = r.TryGetProperty("backdrop_path", out var bp) && bp.ValueKind == JsonValueKind.String ? "https://image.tmdb.org/t/p/w780" + bp.GetString() : null;
            var over = r.TryGetProperty("overview", out var ov) && ov.ValueKind == JsonValueKind.String ? ov.GetString() : null;
            var ext = await Get($"https://api.themoviedb.org/3/{kind}/{id}/external_ids?api_key={k}");
            var imdb = ext != null && ext.Value.TryGetProperty("imdb_id", out var im) && im.ValueKind == JsonValueKind.String ? im.GetString() : null;
            return string.IsNullOrEmpty(imdb) ? null : new Meta(imdb!, type, name, poster, over, date.Length >= 4 ? date.Substring(0, 4) : "") { Background = back };
        }).ToList();
        foreach (var m in await Task.WhenAll(tasks)) if (m != null) res.Add(m);
        return res;
    }

    public static async Task<List<(string name, string? logo)>> Companies(string key, string type, string imdbId)
    {
        var res = new List<(string, string?)>();
        var k = Uri.EscapeDataString(key);
        var f = await Get($"https://api.themoviedb.org/3/find/{Uri.EscapeDataString(imdbId)}?api_key={k}&external_source=imdb_id");
        if (f == null) return res;
        string kind = type == "series" ? "tv" : "movie";
        if (!f.Value.TryGetProperty(kind + "_results", out var rs) || rs.ValueKind != JsonValueKind.Array || rs.GetArrayLength() == 0) return res;
        var id = rs[0].GetProperty("id").GetInt64();
        var d = await Get($"https://api.themoviedb.org/3/{kind}/{id}?api_key={k}");
        if (d == null) return res;
        foreach (var field in new[] { "networks", "production_companies" })
            if (d.Value.TryGetProperty(field, out var arr) && arr.ValueKind == JsonValueKind.Array)
                foreach (var c in arr.EnumerateArray())
                {
                    var n = c.TryGetProperty("name", out var nn) ? nn.GetString() : null; if (n == null) continue;
                    var lp = c.TryGetProperty("logo_path", out var l) && l.ValueKind == JsonValueKind.String ? "https://image.tmdb.org/t/p/w185" + l.GetString() : null;
                    if (!res.Any(x => x.Item1 == n)) res.Add((n, lp));
                }
        return res;
    }
}
