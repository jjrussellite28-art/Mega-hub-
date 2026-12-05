using System.Text.Json;
using System.Xml.Linq;

namespace MegaHubPlus;

// Weather chip (Open-Meteo, no key) and the News tab (any RSS feed). Both optional, both need nothing but internet.
public static class Weather
{
    public static string? Text;
    public static Action? Changed;
    static DateTime last = DateTime.MinValue;
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };

    static string Icon(int code) => code == 0 ? "☀" : code <= 3 ? "⛅" : code <= 48 ? "☁" : code <= 67 || (code >= 80 && code <= 82) ? "☂" : code <= 77 || code == 85 || code == 86 ? "❄" : "⚡";

    public static async Task RefreshAsync(AppSettings s, bool force = false)
    {
        if (string.IsNullOrWhiteSpace(s.WeatherCity)) { Text = null; Changed?.Invoke(); return; }
        if (!force && DateTime.UtcNow - last < TimeSpan.FromMinutes(30) && Text != null) return;
        try
        {
            using var g = JsonDocument.Parse(await http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=1&name=" + Uri.EscapeDataString(s.WeatherCity.Trim())));
            if (!g.RootElement.TryGetProperty("results", out var rs) || rs.GetArrayLength() == 0) { Text = "?"; Changed?.Invoke(); return; }
            var lat = rs[0].GetProperty("latitude").GetDouble(); var lon = rs[0].GetProperty("longitude").GetDouble();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            using var w = JsonDocument.Parse(await http.GetStringAsync("https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString(inv) + "&longitude=" + lon.ToString(inv) + "&current=temperature_2m,weather_code&temperature_unit=fahrenheit"));
            var cur = w.RootElement.GetProperty("current");
            Text = Icon(cur.GetProperty("weather_code").GetInt32()) + " " + Math.Round(cur.GetProperty("temperature_2m").GetDouble()) + "°F";
            last = DateTime.UtcNow;
            Changed?.Invoke();
        }
        catch (Exception e) { AppLog.Write("weather: " + e.Message); }
    }
}

public static class News
{
    public record Item(string Title, string Link, string When);
    public static List<Item> Items = new();
    public static string Status = "Loading...";
    public static Action? Changed;
    public static Action? OpenSetup;   // opens the News screen straight into adding a source
    static DateTime last = DateTime.MinValue;
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public static async Task RefreshAsync(AppSettings s, bool force = false)
    {
        if (!force && DateTime.UtcNow - last < TimeSpan.FromMinutes(15) && Items.Count > 0) return;
        bool feed = !string.IsNullOrWhiteSpace(s.NewsFeed), ra = !string.IsNullOrWhiteSpace(s.RaKey);
        // blank until the player adds their own source (no built-in news site)
        if (!feed && !ra)
        {
            Items = new(); last = DateTime.MinValue;
            Status = "No news yet. Press A to add your own news source (an RSS link), or add your RetroAchievements key in Settings to see new and upcoming sets.";
            Changed?.Invoke();
            return;
        }
        var all = new List<Item>(); var notes = new List<string>();
        http.DefaultRequestHeaders.UserAgent.TryParseAdd("MegaHubPlus");
        if (ra)
        {
            try { all.AddRange(await RaItems(s.RaKey!.Trim())); }
            catch (Exception e) { notes.Add("RetroAchievements: could not load (" + e.Message + ")"); AppLog.Write("ra news: " + e.Message); }
        }
        if (feed)
        {
            try
            {
                var doc = XDocument.Parse(await http.GetStringAsync(s.NewsFeed!.Trim()));
                all.AddRange(doc.Descendants("item").Take(30).Select(i => new Item(
                    (string?)i.Element("title") ?? "", (string?)i.Element("link") ?? "",
                    DateTimeOffset.TryParse((string?)i.Element("pubDate"), out var d) ? d.LocalDateTime.ToString("MMM d, h:mm tt") : "")).Where(i => i.Title != "" && i.Link.StartsWith("http")));
            }
            catch (Exception e) { notes.Add("Could not load the news: " + e.Message); AppLog.Write("news: " + e.Message); }
        }
        Items = all; Status = all.Count == 0 ? (notes.Count > 0 ? string.Join("  ", notes) : "No stories found.") : "";
        if (all.Count > 0) last = DateTime.UtcNow;
        Changed?.Invoke();
    }

    // RetroAchievements: sets people are making right now, and sets that were just finished (data from retroachievements.org with your own key)
    static async Task<List<Item>> RaItems(string key)
    {
        var l = new List<Item>();
        foreach (var (path, label) in new[] { ("API_GetClaims.php", "New set"), ("API_GetActiveClaims.php", "Coming soon") })
        {
            using var doc = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("https://retroachievements.org/API/" + path + "?y=" + Uri.EscapeDataString(key)));
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
            string Str(System.Text.Json.JsonElement e, string n) => e.TryGetProperty(n, out var v) ? (v.ValueKind == System.Text.Json.JsonValueKind.String ? v.GetString() ?? "" : v.ToString()) : "";
            int count = 0;
            foreach (var c in doc.RootElement.EnumerateArray())
            {
                if (path == "API_GetClaims.php")
                {
                    var st = Str(c, "Status");
                    if (!(st.Contains("Complete", StringComparison.OrdinalIgnoreCase) || st == "1")) continue;   // only sets that were finished
                }
                var title = Str(c, "GameTitle"); var id = Str(c, "GameID"); if (title == "" || id == "") continue;
                var when = Str(c, path == "API_GetClaims.php" ? "DoneTime" : "Created");
                var shown = DateTime.TryParse(when, out var dt) ? dt.ToLocalTime().ToString("MMM d") : when;
                var cons = Str(c, "ConsoleName");
                l.Add(new Item(label + ": " + title + (cons == "" ? "" : " (" + cons + ")"), "https://retroachievements.org/game/" + id, shown + "  ·  RetroAchievements"));
                if (++count >= 15) break;
            }
        }
        return l;
    }
}
