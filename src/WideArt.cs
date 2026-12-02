using System.Text.Json;

namespace MegaHubPlus;

// Finds a sharp 16:9 picture for each Steam game (a Steam screenshot (the store's own page background turned out too dark)),
// so the Games screen fills the whole screen without bars or cropping. Saved once, then used automatically.
public static class WideArt
{
    static readonly System.Net.Http.HttpClient http = MakeHttp();
    static System.Net.Http.HttpClient MakeHttp() { var h = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus"); return h; }
    static bool running;

    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "wide2");
    public static string PathFor(Game g) => Path.Combine(Dir, GameRowStyle.FileKey(g) + ".jpg");
    public static string? Existing(Game g) { try { var f = PathFor(g); return File.Exists(f) ? f : null; } catch { return null; } }

    static async Task<string?> Details(Game g)
    {
        var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "cache");
        Directory.CreateDirectory(cache);
        var file = Path.Combine(cache, "app_" + g.AppId + ".json");
        if (File.Exists(file)) return await File.ReadAllTextAsync(file);
        var json = await http.GetStringAsync("https://store.steampowered.com/api/appdetails?appids=" + g.AppId + "&l=english");
        await File.WriteAllTextAsync(file, json);
        return json;
    }

    static bool WideEnough(byte[] bytes)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            var b = new Avalonia.Media.Imaging.Bitmap(ms);
            double a = (double)b.PixelSize.Width / b.PixelSize.Height;
            return b.PixelSize.Width >= 900 && a >= 1.6 && a <= 1.9;
        }
        catch (Exception e) { why = "decode " + e.Message; return false; }
    }
    static string why = "";

    // one game at a time, slowly; calls done() on the UI thread after each new picture
    public static void Prefetch(IEnumerable<Game> games, Action done)
    {
        if (running) return;
        running = true;
        var list = games.Where(g => g.AppId != null && Existing(g) == null).ToList();
        int got = 0; string lastErr = "";
        _ = Task.Run(async () =>
        {
            try
            {
                Directory.CreateDirectory(Dir);
                foreach (var g in list)
                {
                    try
                    {
                        var json = await Details(g);
                        if (json == null) continue;
                        using var doc = JsonDocument.Parse(json);
                        var d = doc.RootElement.GetProperty(g.AppId!).GetProperty("data");
                        var urls = new List<string>();
                        if (d.TryGetProperty("screenshots", out var sh) && sh.ValueKind == JsonValueKind.Array)
                            foreach (var s in sh.EnumerateArray().Take(6)) if (s.TryGetProperty("path_full", out var pf) && pf.GetString() is { } u) urls.Add(u);
                        if (urls.Count == 0) lastErr = g.Title + ": Steam lists no screenshots";
                        foreach (var u in urls)
                        {
                            var bytes = await http.GetByteArrayAsync(u);
                            if (!WideEnough(bytes)) { if (why == "") why = "bad size"; continue; }
                            await File.WriteAllBytesAsync(PathFor(g), bytes); got++;
                            Avalonia.Threading.Dispatcher.UIThread.Post(() => done());
                            break;
                        }
                    }
                    catch (Exception e) { lastErr = e.Message; AppLog.Write("wide art " + g.Title + ": " + e.Message); }
                    await Task.Delay(500);
                }
            }
            finally { running = false; if (list.Count > 0) Notices.Add("Wallpapers", "16:9 pictures: " + got + " of " + list.Count + " found." + (lastErr != "" ? " Last problem: " + lastErr : "") + (why != "" ? " (" + why + ")" : "")); }
        });
    }
}
