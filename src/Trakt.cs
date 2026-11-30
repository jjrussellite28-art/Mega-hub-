using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// Trakt (watchlist + history). You make your own free Trakt app and paste its Client ID and Secret; sign-in is the device code flow.
static class Trakt
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    const string Api = "https://api.trakt.tv";

    static HttpRequestMessage Req(AppSettings s, HttpMethod m, string path, object? body = null)
    {
        var r = new HttpRequestMessage(m, Api + path);
        r.Headers.Add("trakt-api-version", "2");
        r.Headers.Add("trakt-api-key", s.TraktClientId ?? "");
        if (!string.IsNullOrEmpty(s.TraktToken)) r.Headers.Add("Authorization", "Bearer " + s.TraktToken);
        if (body != null) r.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return r;
    }

    public static bool Ready(AppSettings s) => !string.IsNullOrEmpty(s.TraktClientId) && !string.IsNullOrEmpty(s.TraktSecret);
    public static bool SignedIn(AppSettings s) => !string.IsNullOrEmpty(s.TraktToken);

    public static async Task<(string code, string url, string device, int interval, int expires)?> StartDevice(AppSettings s)
    {
        try
        {
            using var r = await http.SendAsync(Req(s, HttpMethod.Post, "/oauth/device/code", new { client_id = s.TraktClientId }));
            if (!r.IsSuccessStatusCode) return null;
            using var d = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
            var e = d.RootElement;
            return (e.GetProperty("user_code").GetString()!, e.GetProperty("verification_url").GetString()!, e.GetProperty("device_code").GetString()!, e.GetProperty("interval").GetInt32(), e.GetProperty("expires_in").GetInt32());
        }
        catch (Exception ex) { AppLog.Write("trakt device: " + ex.Message); return null; }
    }

    // polls until you approve on trakt.tv/activate; true when signed in
    public static async Task<bool> WaitForApproval(AppSettings s, string device, int interval, int expires, CancellationToken ct)
    {
        var end = DateTime.UtcNow.AddSeconds(expires);
        while (DateTime.UtcNow < end && !ct.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(Math.Max(3, interval)), ct); } catch { return false; }
            try
            {
                using var r = await http.SendAsync(Req(s, HttpMethod.Post, "/oauth/device/token", new { code = device, client_id = s.TraktClientId, client_secret = s.TraktSecret }));
                if (r.IsSuccessStatusCode)
                {
                    using var d = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                    s.TraktToken = d.RootElement.GetProperty("access_token").GetString();
                    s.Save(); return true;
                }
                if ((int)r.StatusCode is 404 or 409 or 410 or 418) return false;
            }
            catch (Exception ex) { AppLog.Write("trakt poll: " + ex.Message); }
        }
        return false;
    }

    // watchlist ("watchlist") or watched history ("history")
    public static async Task<List<Meta>> List(AppSettings s, string what)
    {
        var list = new List<Meta>();
        try
        {
            using var r = await http.SendAsync(Req(s, HttpMethod.Get, what == "history" ? "/sync/history?limit=40" : "/sync/watchlist?limit=60"));
            if (!r.IsSuccessStatusCode) return list;
            using var d = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
            var seen = new HashSet<string>();
            foreach (var e in d.RootElement.EnumerateArray())
            {
                var type = e.TryGetProperty("type", out var t) ? t.GetString() : null;
                string? kind = type == "movie" ? "movie" : (type is "show" or "episode" ? "show" : null);
                if (kind == null) continue;
                var node = e.TryGetProperty(kind, out var n) ? n : default;
                if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty("ids", out var ids) || !ids.TryGetProperty("imdb", out var im) || im.ValueKind != JsonValueKind.String) continue;
                var imdb = im.GetString()!;
                if (!seen.Add(imdb)) continue;
                var title = node.TryGetProperty("title", out var tt) ? tt.GetString() ?? "" : "";
                var year = node.TryGetProperty("year", out var yy) && yy.ValueKind == JsonValueKind.Number ? yy.GetInt32().ToString() : "";
                list.Add(new Meta(imdb, kind == "movie" ? "movie" : "series", title, $"https://images.metahub.space/poster/small/{imdb}/img", null, year));
            }
        }
        catch (Exception ex) { AppLog.Write("trakt list: " + ex.Message); }
        return list;
    }

    // tell Trakt you watched something. id is an IMDb id, or tt123:1:2 for show 123 season 1 episode 2
    public static async Task MarkWatched(AppSettings s, string type, string id)
    {
        if (!SignedIn(s)) return;
        try
        {
            var parts = id.Split(':');
            object body = type == "movie"
                ? new { movies = new[] { new { ids = new { imdb = parts[0] } } } }
                : new { shows = new[] { new { ids = new { imdb = parts[0] }, seasons = parts.Length >= 3 ? new[] { new { number = int.Parse(parts[1]), episodes = new[] { new { number = int.Parse(parts[2]) } } } } : null } } };
            using var r = await http.SendAsync(Req(s, HttpMethod.Post, "/sync/history", body));
        }
        catch (Exception ex) { AppLog.Write("trakt mark: " + ex.Message); }
    }

    // start / stop while you watch; Trakt marks it watched itself once you pass about 80%
    public static async Task Scrobble(AppSettings s, string action, string type, string id, double progress)
    {
        if (!SignedIn(s)) return;
        try
        {
            var parts = id.Split(':');
            object body = type == "movie"
                ? new { movie = new { ids = new { imdb = parts[0] } }, progress }
                : new { show = new { ids = new { imdb = parts[0] } }, episode = new { season = parts.Length >= 3 ? int.Parse(parts[1]) : 1, number = parts.Length >= 3 ? int.Parse(parts[2]) : 1 }, progress };
            using var r = await http.SendAsync(Req(s, HttpMethod.Post, "/scrobble/" + action, body));
        }
        catch (Exception ex) { AppLog.Write("trakt scrobble: " + ex.Message); }
    }
}
