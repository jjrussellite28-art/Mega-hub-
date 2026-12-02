using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// IGDB (the game database Playnite also uses): wide artwork, description, developer, publisher, genres.
// Optional add-on. Each person pastes their own free Twitch Client ID + Secret in Settings. Everything is saved on this PC.
public static class Igdb
{
    public record Meta(string? Summary, string? Dev, string? Pub, string? Date, string? Genres, string? ArtFile, string? Trailer = null);

    // Free game-info service (a Cloudflare Worker that holds the secret key). Used when the person has not entered their own IGDB key.
    // The address lives only here so it is easy to change.
    const string WorkerUrl = "https://megahub-info.megahubplus.workers.dev/lookup";

    static string? token;
    static DateTime tokenUntil;
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    static AppSettings? st;

    public static void Init(AppSettings s) => st = s;
    public static bool Configured => st != null && st.IgdbOwn && !string.IsNullOrWhiteSpace(st.IgdbId) && !string.IsNullOrWhiteSpace(st.IgdbSecret);

    static string Dir
    {
        get
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "igdb");
            Directory.CreateDirectory(d);
            return d;
        }
    }

    static string Key(Game g) => g.AppId ?? new string(g.Title.Where(char.IsLetterOrDigit).ToArray());

    public static string? ArtPath(Game g)
    {
        try { var f = Path.Combine(Dir, Key(g) + ".jpg"); return File.Exists(f) ? f : null; } catch { return null; }
    }

    static async Task<string?> Token()
    {
        if (token != null && DateTime.UtcNow < tokenUntil) return token;
        var url = "https://id.twitch.tv/oauth2/token?client_id=" + Uri.EscapeDataString(st!.IgdbId!.Trim())
                + "&client_secret=" + Uri.EscapeDataString(st.IgdbSecret!.Trim()) + "&grant_type=client_credentials";
        using var resp = await http.PostAsync(url, null);
        if (!resp.IsSuccessStatusCode) throw new Exception("IGDB sign-in failed (" + (int)resp.StatusCode + "). Check the Client ID and Secret.");
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        token = doc.RootElement.GetProperty("access_token").GetString();
        tokenUntil = DateTime.UtcNow.AddSeconds(doc.RootElement.GetProperty("expires_in").GetInt32() - 600);
        return token;
    }

    // Finds the game on IGDB, saves its info and the best wide picture. Cached after the first time.
    public static async Task<Meta?> GetAsync(Game g)
    {
        if (!Configured) return await GetViaWorker(g);
        try
        {
            var metaFile = Path.Combine(Dir, Key(g) + ".json");
            var artFile = Path.Combine(Dir, Key(g) + ".jpg");
            string json;
            if (File.Exists(metaFile)) json = await File.ReadAllTextAsync(metaFile);
            else
            {
                var tk = await Token();
                var name = g.Title.Replace("™", "").Replace("®", "").Replace("\"", "");
                var body = "search \"" + name + "\"; fields name,summary,first_release_date,genres.name,involved_companies.developer,involved_companies.publisher,involved_companies.company.name,artworks.image_id,screenshots.image_id,cover.image_id; limit 1;";
                using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games") { Content = new StringContent(body, Encoding.UTF8, "text/plain") };
                req.Headers.Add("Client-ID", st!.IgdbId!.Trim());
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tk);
                using var resp = await http.SendAsync(req);
                if (!resp.IsSuccessStatusCode) throw new Exception("IGDB search failed (" + (int)resp.StatusCode + ")");
                json = await resp.Content.ReadAsStringAsync();
                await File.WriteAllTextAsync(metaFile, json);
            }
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.GetArrayLength() == 0) return null;
            var d = doc.RootElement[0];

            if (!File.Exists(artFile))
            {
                string? id = null;
                if (d.TryGetProperty("artworks", out var aw) && aw.GetArrayLength() > 0) id = aw[0].GetProperty("image_id").GetString();
                else if (d.TryGetProperty("screenshots", out var ss) && ss.GetArrayLength() > 0) id = ss[0].GetProperty("image_id").GetString();
                if (id != null)
                {
                    var bytes = await http.GetByteArrayAsync("https://images.igdb.com/igdb/image/upload/t_1080p/" + id + ".jpg");
                    if (bytes.Length > 10000) await File.WriteAllBytesAsync(artFile, bytes);
                }
            }

            string? Companies(string flag)
            {
                if (!d.TryGetProperty("involved_companies", out var ic)) return null;
                var list = ic.EnumerateArray().Where(c => c.TryGetProperty(flag, out var f) && f.ValueKind == JsonValueKind.True)
                             .Select(c => c.TryGetProperty("company", out var co) && co.TryGetProperty("name", out var n) ? n.GetString() : null).Where(x => x != null);
                var s = string.Join(", ", list);
                return s == "" ? null : s;
            }
            string? genres = d.TryGetProperty("genres", out var gn) ? string.Join(", ", gn.EnumerateArray().Select(x => x.GetProperty("name").GetString())) : null;
            string? date = d.TryGetProperty("first_release_date", out var fr) ? DateTimeOffset.FromUnixTimeSeconds(fr.GetInt64()).ToString("MMM d, yyyy") : null;
            return new Meta(d.TryGetProperty("summary", out var sm) ? sm.GetString() : null, Companies("developer"), Companies("publisher"), date, genres,
                File.Exists(artFile) ? artFile : null);
        }
        catch (Exception e) { AppLog.Write("igdb: " + e.Message); return null; }
    }

    // Order: saved on this PC first, then the free service, quietly giving up if it does not answer.
    static async Task<Meta?> GetViaWorker(Game g)
    {
        try
        {
            var file = Path.Combine(Dir, Key(g) + ".w2.json");
            var artFile = Path.Combine(Dir, Key(g) + ".jpg");
            string? json = null;
            if (File.Exists(file))
            {
                var txt = await File.ReadAllTextAsync(file);
                // a "not found" answer is tried again after a week, real answers are kept
                if (txt.Trim() != "null" || DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromDays(7)) json = txt;
            }
            if (json == null)
            {
                var name = g.Title.Replace("™", "").Replace("®", "").Trim();
                if (name.Length == 0) return null;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6));
                var payload = JsonSerializer.Serialize(new { names = new[] { name } });
                using var resp = await http.PostAsync(WorkerUrl, new StringContent(payload, Encoding.UTF8, "application/json"), cts.Token);
                if (!resp.IsSuccessStatusCode) return null;
                using var all = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                var results = all.RootElement.GetProperty("results");
                json = results.TryGetProperty(name, out var one) ? one.GetRawText() : "null";
                await File.WriteAllTextAsync(file, json);
            }
            using var doc = JsonDocument.Parse(json);
            var d = doc.RootElement;
            if (d.ValueKind != JsonValueKind.Object) return null;
            string? Str(string n) => d.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            if (!File.Exists(artFile))
            {
                var url = Str("artwork") ?? Str("screenshot");
                if (url != null && url.StartsWith("https://images.igdb.com/"))
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                    var bytes = await http.GetByteArrayAsync(url, cts.Token);
                    if (bytes.Length > 10000) await File.WriteAllBytesAsync(artFile, bytes);
                }
            }
            var wideFile = Path.Combine(WideDir, Key(g) + ".jpg");
            if (!File.Exists(wideFile) && Str("wide") is { } wu && wu.StartsWith("https://images.igdb.com/"))
            {
                using var cts2 = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var wb = await http.GetByteArrayAsync(wu, cts2.Token);
                if (wb.Length > 20000) await File.WriteAllBytesAsync(wideFile, wb);
            }
            string? date = d.TryGetProperty("released", out var fr) && fr.ValueKind == JsonValueKind.Number ? DateTimeOffset.FromUnixTimeSeconds(fr.GetInt64()).ToString("MMM d, yyyy") : null;
            return new Meta(Str("summary"), Str("developer"), Str("publisher"), date, Str("genres"), File.Exists(artFile) ? artFile : null, Str("trailer"));
        }
        catch (Exception e) { AppLog.Write("igdb service: " + e.Message); return null; }
    }

    // a true 16:9 piece of key art (the biggest size IGDB has), used to fill the whole screen
    static string WideDir { get { var d = Path.Combine(Dir, "wide16"); Directory.CreateDirectory(d); return d; } }
    public static string? WidePath(Game g)
    {
        try { var f = Path.Combine(WideDir, Key(g) + ".jpg"); return File.Exists(f) ? f : null; } catch { return null; }
    }

    static async Task WideAsync(Game g)
    {
        try
        {
            var file = Path.Combine(WideDir, Key(g) + ".jpg"); var none = file + ".none";
            if (File.Exists(file) || (File.Exists(none) && DateTime.UtcNow - File.GetLastWriteTimeUtc(none) < TimeSpan.FromDays(14))) return;
            var tk = await Token();
            var name = g.Title.Replace("\u2122", "").Replace("\u00AE", "").Replace("\"", "");
            var body = "search \"" + name + "\"; fields artworks.image_id,artworks.width,artworks.height; limit 1;";
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games") { Content = new StringContent(body, Encoding.UTF8, "text/plain") };
            req.Headers.Add("Client-ID", st!.IgdbId!.Trim());
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tk);
            using var resp = await http.SendAsync(req);
            if (!resp.IsSuccessStatusCode) return;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            string? best = null; double bestScore = 1e9;
            if (doc.RootElement.GetArrayLength() > 0 && doc.RootElement[0].TryGetProperty("artworks", out var aw))
                foreach (var a in aw.EnumerateArray())
                {
                    if (!a.TryGetProperty("width", out var w) || !a.TryGetProperty("height", out var h) || h.GetInt32() == 0) continue;
                    double ar = (double)w.GetInt32() / h.GetInt32();
                    if (ar < 1.65 || ar > 1.9) continue;   // only real 16:9 pictures
                    double score = Math.Abs(ar - 16.0 / 9) * 1000 - w.GetInt32() / 100.0;
                    if (score < bestScore) { bestScore = score; best = a.GetProperty("image_id").GetString(); }
                }
            if (best == null) { await File.WriteAllTextAsync(none, "none"); return; }
            var bytes = await http.GetByteArrayAsync("https://images.igdb.com/igdb/image/upload/t_original/" + best + ".jpg");
            if (bytes.Length > 20000) await File.WriteAllBytesAsync(file, bytes);
        }
        catch (Exception e) { AppLog.Write("igdb wide: " + e.Message); }
    }

    // fetch art for every game in the background, one at a time
    public static async Task PrefetchAsync(IEnumerable<Game> games)
    {
        if (Configured) foreach (var g in games.ToList()) { await WideAsync(g); await Task.Delay(300); }
        else foreach (var g in games.ToList()) { if (WidePath(g) == null) { await GetViaWorker(g); await Task.Delay(300); } }
        foreach (var g in games.ToList())
        {
            if (ArtPath(g) != null) continue;
            await GetAsync(g);
            await Task.Delay(300);
        }
    }

    public static async Task<string> Test()
    {
        if (st == null || string.IsNullOrWhiteSpace(st.IgdbId) || string.IsNullOrWhiteSpace(st.IgdbSecret)) return "Enter the Client ID and Secret first.";
        try { token = null; await Token(); return "Connected to IGDB."; }
        catch (Exception e) { return e.Message; }
    }
}
