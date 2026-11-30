using System.Net.Http;
using System.Text.Json;

namespace MegaHubPlus;

public class AddonLink { public string Name { get; set; } = ""; public string Base { get; set; } = ""; }

public record Meta(string Id, string Type, string Name, string? Poster, string? Description, string? Year);
public record Episode(string Id, string Title, int Season, int Number);
public record AddonInfo(string Name, string Base, string Desc, bool Streams, bool Subs, bool Catalog);
public record StreamItem(string Source, string Title, string? Url, string? InfoHash);

// Talks to Stremio-style add-ons: plain web addresses that return JSON lists. The app ships with Cinemeta (the public catalogue) only;
// any other add-on is a link the person adds themselves.
static class StremioAddons
{
    public const string Cinemeta = "https://v3-cinemeta.strem.io";
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };

    // accepts stremio://host/path/manifest.json or https://host/path/manifest.json (or the folder without manifest.json)
    public static string? NormalizeBase(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) return null;
        if (t.StartsWith("stremio://", StringComparison.OrdinalIgnoreCase)) t = "https://" + t.Substring(10);
        if (!t.Contains("://")) t = "https://" + t;
        if (t.EndsWith("/manifest.json", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - "/manifest.json".Length);
        t = t.TrimEnd('/');
        return Uri.TryCreate(t, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https") ? t : null;
    }

    static async Task<JsonElement?> Get(string url)
    {
        try
        {
            using var r = await http.GetAsync(url);
            if (!r.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
            return doc.RootElement.Clone();
        }
        catch (Exception ex) { AppLog.Write("addon get: " + ex.Message); return null; }
    }

    // reads the add-on's name from its manifest, so the list shows something readable
    public static async Task<string?> ManifestName(string baseUrl)
    {
        var j = await Get(baseUrl + "/manifest.json");
        if (j == null || j.Value.ValueKind != JsonValueKind.Object) return null;
        return j.Value.TryGetProperty("name", out var n) ? n.GetString() ?? "Add-on" : "Add-on";
    }

    static string? Str(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static async Task<List<Meta>> Catalog(string type, string search = "")
    {
        var path = search.Length == 0 ? $"/catalog/{type}/top.json" : $"/catalog/{type}/top/search={Uri.EscapeDataString(search)}.json";
        var j = await Get(Cinemeta + path);
        var list = new List<Meta>();
        if (j != null && j.Value.TryGetProperty("metas", out var ms) && ms.ValueKind == JsonValueKind.Array)
            foreach (var m in ms.EnumerateArray())
            {
                var id = Str(m, "id"); var name = Str(m, "name");
                if (id == null || name == null) continue;
                list.Add(new Meta(id, type, name, Str(m, "poster"), Str(m, "description"), Str(m, "releaseInfo") ?? Str(m, "year")));
                if (list.Count >= 60) break;
            }
        return list;
    }

    public static async Task<(string? desc, List<Episode> eps)> Detail(string type, string id)
    {
        var j = await Get($"{Cinemeta}/meta/{type}/{Uri.EscapeDataString(id)}.json");
        var eps = new List<Episode>(); string? desc = null;
        if (j != null && j.Value.TryGetProperty("meta", out var m))
        {
            desc = Str(m, "description");
            if (m.TryGetProperty("videos", out var vs) && vs.ValueKind == JsonValueKind.Array)
                foreach (var v in vs.EnumerateArray())
                {
                    var vid = Str(v, "id"); if (vid == null) continue;
                    int sn = v.TryGetProperty("season", out var s1) && s1.ValueKind == JsonValueKind.Number ? s1.GetInt32() : 0;
                    int en = v.TryGetProperty("episode", out var e1) && e1.ValueKind == JsonValueKind.Number ? e1.GetInt32() : (v.TryGetProperty("number", out var e2) && e2.ValueKind == JsonValueKind.Number ? e2.GetInt32() : 0);
                    if (sn <= 0) continue;
                    eps.Add(new Episode(vid, Str(v, "title") ?? Str(v, "name") ?? "Episode " + en, sn, en));
                }
        }
        return (desc, eps.OrderBy(e => e.Season).ThenBy(e => e.Number).ToList());
    }

    // asks every add-on you added for streams of this title
    public static async Task<List<StreamItem>> Streams(IEnumerable<AddonLink> addons, string type, string id)
    {
        var all = new List<StreamItem>();
        var jobs = addons.Select(async a =>
        {
            var j = await Get($"{a.Base}/stream/{type}/{Uri.EscapeDataString(id)}.json");
            var got = new List<StreamItem>();
            if (j != null && j.Value.TryGetProperty("streams", out var ss) && ss.ValueKind == JsonValueKind.Array)
                foreach (var s in ss.EnumerateArray())
                {
                    var title = (Str(s, "title") ?? Str(s, "description") ?? Str(s, "name") ?? "Stream").Replace("\n", " · ");
                    got.Add(new StreamItem(a.Name, title, Str(s, "url"), Str(s, "infoHash")));
                    if (got.Count >= 40) break;
                }
            return got;
        }).ToList();
        foreach (var r in await Task.WhenAll(jobs)) all.AddRange(r);
        return all;
    }

    // Stremio's own published list of community add-ons (the same list the Stremio app shows)
    public static async Task<List<AddonInfo>> Collection()
    {
        var list = new List<AddonInfo>();
        var j = await Get("https://api.strem.io/addonscollection.json");
        if (j == null || j.Value.ValueKind != JsonValueKind.Array) return list;
        foreach (var e in j.Value.EnumerateArray())
        {
            var url = Str(e, "transportUrl");
            if (url == null || !e.TryGetProperty("manifest", out var m)) continue;
            var b = NormalizeBase(url); var name = Str(m, "name");
            if (b == null || name == null) continue;
            bool st = false, su = false, ca = false;
            if (m.TryGetProperty("resources", out var rs) && rs.ValueKind == JsonValueKind.Array)
                foreach (var r in rs.EnumerateArray())
                {
                    var rn = r.ValueKind == JsonValueKind.String ? r.GetString() : Str(r, "name");
                    if (rn == "stream") st = true; else if (rn == "subtitles") su = true; else if (rn == "catalog") ca = true;
                }
            if (m.TryGetProperty("catalogs", out var cs) && cs.ValueKind == JsonValueKind.Array && cs.GetArrayLength() > 0) ca = true;
            list.Add(new AddonInfo(name, b, Str(m, "description") ?? "", st, su, ca));
        }
        return list;
    }
}
