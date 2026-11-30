using System.Net.Http;
using System.Text.Json;

namespace MegaHubPlus;

// Xbox friends through OpenXBL (xbl.io) with YOUR OWN free key, and itch.io owned games with YOUR OWN key. Keys stay on this PC.
public static class Xbl
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };

    public static async Task<List<SteamFriend>> Friends(AppSettings s)
    {
        var res = new List<SteamFriend>();
        try
        {
            using var rq = new HttpRequestMessage(HttpMethod.Get, "https://xbl.io/api/v2/friends");
            rq.Headers.Add("X-Authorization", s.XblKey!); rq.Headers.Add("Accept", "application/json");
            using var resp = await http.SendAsync(rq);
            if (!resp.IsSuccessStatusCode) return res;
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            if (!d.RootElement.TryGetProperty("people", out var ps)) return res;
            foreach (var p in ps.EnumerateArray())
            {
                string St(string k) => p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
                bool on = St("presenceState") == "Online";
                var name = St("displayName"); if (name == "") name = St("gamertag");
                res.Add(new SteamFriend("xbl:" + St("xuid"), name + "  (Xbox)", St("displayPicRaw"), on ? 1 : 0, on && St("presenceText") != "" ? St("presenceText") : null));
            }
        }
        catch (Exception ex) { AppLog.Write("xbl: " + ex.Message); }
        return res.OrderByDescending(f => f.State).ToList();
    }
}

public record ItchGame(string Title, string Url, string? Cover);

public static class Itch
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };

    public static async Task<List<ItchGame>> Owned(AppSettings s)
    {
        var res = new List<ItchGame>();
        try
        {
            for (int page = 1; page <= 5; page++)
            {
                var json = await http.GetStringAsync($"https://itch.io/api/1/{Uri.EscapeDataString(s.ItchKey!)}/my-owned-keys?page={page}");
                using var d = JsonDocument.Parse(json);
                if (!d.RootElement.TryGetProperty("owned_keys", out var ks) || ks.GetArrayLength() == 0) break;
                foreach (var k in ks.EnumerateArray())
                {
                    if (!k.TryGetProperty("game", out var g)) continue;
                    string? St(string n) => g.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                    res.Add(new ItchGame(St("title") ?? "?", St("url") ?? "https://itch.io", St("cover_url")));
                }
            }
        }
        catch (Exception ex) { AppLog.Write("itch: " + ex.Message.Replace(s.ItchKey ?? "-", "")); }
        return res.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
