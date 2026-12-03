using System.Net.Http;
using System.Text.Json;

namespace MegaHubPlus;

public class AddonLink
{
    public string Name { get; set; } = ""; public string Base { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool Known { get; set; }      // flags below were read from its manifest
    public bool Streams { get; set; } public bool Subs { get; set; } public bool Catalog { get; set; } public bool NeedsDebrid { get; set; }
    public string Badges() => string.Join(" · ", new[] { Streams ? "▶ STREAMS" : null, Subs ? "💬 SUBTITLES" : null, Catalog ? "☰ LISTS" : null, NeedsDebrid ? "🔑 NEEDS DEBRID" : null }.Where(x => x != null));
}

public record Meta(string Id, string Type, string Name, string? Poster, string? Description, string? Year) { public string? Background { get; init; } }
public record Episode(string Id, string Title, int Season, int Number, string? Thumb = null, string? Overview = null);
public record CastMember(string Name, string Role, string? Photo);
public record TitleMeta(string Name, string? Poster, string? Background, string? Logo, string Description, string Genres, string Runtime, string Year, string Rating, List<CastMember> Cast, List<Episode> Episodes);
public record AddonInfo(string Name, string Base, string Desc, bool Streams, bool Subs, bool Catalog)
{
    public bool NeedsDebrid => Desc.Contains("debrid", StringComparison.OrdinalIgnoreCase);
    public AddonLink ToLink() => new() { Name = Name, Base = Base, Known = true, Streams = Streams, Subs = Subs, Catalog = Catalog, NeedsDebrid = NeedsDebrid };
}
public record StreamItem(string Source, string Title, string? Url, string? InfoHash, string? ExternalUrl = null, int? FileIdx = null, string? Name = null);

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

    // reads an add-on's manifest: name and what it offers
    public static async Task<AddonInfo?> Manifest(string baseUrl)
    {
        var j = await Get(baseUrl + "/manifest.json");
        if (j == null || j.Value.ValueKind != JsonValueKind.Object) return null;
        var m = j.Value;
        bool st = false, su = false, ca = false;
        if (m.TryGetProperty("resources", out var rs) && rs.ValueKind == JsonValueKind.Array)
            foreach (var r in rs.EnumerateArray())
            {
                var rn = r.ValueKind == JsonValueKind.String ? r.GetString() : Str(r, "name");
                if (rn == "stream") st = true; else if (rn == "subtitles") su = true; else if (rn == "catalog") ca = true;
            }
        if (m.TryGetProperty("catalogs", out var cs) && cs.ValueKind == JsonValueKind.Array && cs.GetArrayLength() > 0) ca = true;
        return new AddonInfo(Str(m, "name") ?? "Add-on", baseUrl, Str(m, "description") ?? "", st, su, ca);
    }

    // add-ons made by Stremio itself
    public static readonly AddonInfo[] Official =
    {
        new("OpenSubtitles v3", "https://opensubtitles-v3.strem.io", "Subtitles for movies and series.", false, true, false),
        new("WatchHub", "https://watchhub.strem.io", "Shows which streaming services carry a title (opens their site).", true, false, false),
    };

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
                list.Add(new Meta(id, type, name, Str(m, "poster"), Str(m, "description"), Str(m, "releaseInfo") ?? Str(m, "year")) { Background = Str(m, "background") });
                if (list.Count >= 60) break;
            }
        return list;
    }

    // titles in the same genre, for "More like this"
    public static async Task<List<Meta>> Similar(string type, string genre, string excludeId)
    {
        var j = await Get($"{Cinemeta}/catalog/{type}/top/genre={Uri.EscapeDataString(genre)}.json");
        var list = new List<Meta>();
        if (j != null && j.Value.TryGetProperty("metas", out var ms) && ms.ValueKind == JsonValueKind.Array)
            foreach (var m in ms.EnumerateArray())
            {
                var id = Str(m, "id"); var name = Str(m, "name");
                if (id == null || name == null || id == excludeId) continue;
                list.Add(new Meta(id, type, name, Str(m, "poster"), Str(m, "description"), Str(m, "releaseInfo") ?? Str(m, "year")) { Background = Str(m, "background") });
                if (list.Count >= 16) break;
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
        var jobs = addons.Where(a => a.Enabled && (!a.Known || a.Streams)).Select(async a =>
        {
            var j = await Get($"{a.Base}/stream/{type}/{Uri.EscapeDataString(id)}.json");
            var got = new List<StreamItem>();
            if (j != null && j.Value.TryGetProperty("streams", out var ss) && ss.ValueKind == JsonValueKind.Array)
                foreach (var s in ss.EnumerateArray())
                {
                    var title = (Str(s, "title") ?? Str(s, "description") ?? Str(s, "name") ?? "Stream").Replace("\n", " · ");
                    got.Add(new StreamItem(a.Name, title, Str(s, "url"), Str(s, "infoHash"), Str(s, "externalUrl"), s.TryGetProperty("fileIdx", out var fi) && fi.ValueKind == JsonValueKind.Number ? fi.GetInt32() : null, Str(s, "name")));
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

    // subtitle links from your subtitle add-ons (English first), at most 3
    public static async Task<List<string>> Subtitles(IEnumerable<AddonLink> addons, string type, string id)
    {
        var found = new List<(string url, bool eng)>();
        var jobs = addons.Where(a => a.Enabled && (!a.Known || a.Subs)).Select(async a =>
        {
            var j = await Get($"{a.Base}/subtitles/{type}/{Uri.EscapeDataString(id)}.json");
            var got = new List<(string, bool)>();
            if (j != null && j.Value.TryGetProperty("subtitles", out var ss) && ss.ValueKind == JsonValueKind.Array)
                foreach (var s in ss.EnumerateArray())
                {
                    var u = Str(s, "url"); if (u == null) continue;
                    var l = (Str(s, "lang") ?? "").ToLowerInvariant();
                    got.Add((u, l.StartsWith("en")));
                    if (got.Count >= 12) break;
                }
            return got;
        }).ToList();
        foreach (var r in await Task.WhenAll(jobs)) found.AddRange(r);
        return found.OrderByDescending(f => f.eng).Select(f => f.url).Take(3).ToList();
    }

    // everything the title page needs, from the catalogue's meta reply
    public static async Task<TitleMeta?> FullMeta(string type, string id)
    {
        var j = await Get($"{Cinemeta}/meta/{type}/{Uri.EscapeDataString(id)}.json");
        if (j == null || !j.Value.TryGetProperty("meta", out var m) || m.ValueKind != JsonValueKind.Object) return null;
        var cast = new List<CastMember>();
        if (m.TryGetProperty("app_extras", out var ex) && ex.ValueKind == JsonValueKind.Object && ex.TryGetProperty("cast", out var cs) && cs.ValueKind == JsonValueKind.Array)
            foreach (var c in cs.EnumerateArray()) { var n = Str(c, "name"); if (n != null) cast.Add(new CastMember(n, Str(c, "character") ?? "", Str(c, "photo"))); }
        if (cast.Count == 0 && m.TryGetProperty("cast", out var cn) && cn.ValueKind == JsonValueKind.Array)
            foreach (var c in cn.EnumerateArray()) if (c.ValueKind == JsonValueKind.String) cast.Add(new CastMember(c.GetString()!, "", null));
        var eps = new List<Episode>();
        if (m.TryGetProperty("videos", out var vs) && vs.ValueKind == JsonValueKind.Array)
            foreach (var v in vs.EnumerateArray())
            {
                var vid = Str(v, "id"); if (vid == null) continue;
                int sn = v.TryGetProperty("season", out var s1) && s1.ValueKind == JsonValueKind.Number ? s1.GetInt32() : 0;
                int en = v.TryGetProperty("episode", out var e1) && e1.ValueKind == JsonValueKind.Number ? e1.GetInt32() : (v.TryGetProperty("number", out var e2) && e2.ValueKind == JsonValueKind.Number ? e2.GetInt32() : 0);
                if (sn <= 0) continue;
                eps.Add(new Episode(vid, Str(v, "title") ?? Str(v, "name") ?? "Episode " + en, sn, en, Str(v, "thumbnail"), Str(v, "overview") ?? Str(v, "description")));
            }
        string genres = m.TryGetProperty("genres", out var g) && g.ValueKind == JsonValueKind.Array ? string.Join("  ·  ", g.EnumerateArray().Select(x => x.GetString())) : "";
        return new TitleMeta(Str(m, "name") ?? "", Str(m, "poster"), Str(m, "background"), Str(m, "logo"), Str(m, "description") ?? "", genres,
            Str(m, "runtime") ?? "", Str(m, "releaseInfo") ?? Str(m, "year") ?? "", Str(m, "imdbRating") ?? "", cast, eps.OrderBy(e => e.Season).ThenBy(e => e.Number).ToList());
    }
}
