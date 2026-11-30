using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// DeArrow (by Ajay Ramachandran, dearrow.ajay.app): calmer community-made titles instead of clickbait. Off by default.
// Only a short hash of each video id is sent. Data is CC BY-NC-SA 4.0.
public static class DeArrow
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(8) };

    static async Task<string?> Title(string id)
    {
        try
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id))).ToLowerInvariant().Substring(0, 4);
            using var d = JsonDocument.Parse(await http.GetStringAsync("https://sponsor.ajay.app/api/branding/" + hash));
            if (!d.RootElement.TryGetProperty(id, out var v) || !v.TryGetProperty("titles", out var ts)) return null;
            foreach (var t in ts.EnumerateArray())
            {
                bool orig = t.TryGetProperty("original", out var o) && o.ValueKind == JsonValueKind.True;
                int votes = t.TryGetProperty("votes", out var vo) && vo.ValueKind == JsonValueKind.Number ? vo.GetInt32() : 0;
                bool locked = t.TryGetProperty("locked", out var lk) && lk.ValueKind == JsonValueKind.True;
                if (!orig && (votes >= 0 || locked)) return t.GetProperty("title").GetString()?.Replace(">", "").Trim();
            }
        }
        catch { }
        return null;
    }

    public static async Task<List<YtItem>> Apply(List<YtItem> l)
    {
        var res = await Task.WhenAll(l.Take(30).Select(async i => { var t = await Title(i.Id); return string.IsNullOrWhiteSpace(t) ? i : i with { Title = t! }; }));
        return res.Concat(l.Skip(30)).ToList();
    }
}

// Import the channels you follow: a YouTube Takeout "subscriptions.csv" or a FreeTube export (.db / .json lines).
public static class SubImport
{
    public static List<MediaLink> Read(string path)
    {
        var res = new List<MediaLink>();
        try
        {
            var text = File.ReadAllText(path);
            if (path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var line in text.Split('\n').Skip(1))
                {
                    var c = line.Trim().Split(',');
                    if (c.Length >= 3 && c[0].StartsWith("UC")) res.Add(new MediaLink { Name = string.Join(",", c.Skip(2)).Trim('"'), Url = "https://www.youtube.com/channel/" + c[0] });
                }
            }
            else
            {
                // FreeTube profile export (json) or its subscription lines
                foreach (var m in System.Text.RegularExpressions.Regex.Matches(text, "\"id\"\\s*:\\s*\"(UC[\\w-]{22})\"\\s*,\\s*\"name\"\\s*:\\s*\"([^\"]*)\""))
                {
                    var g = ((System.Text.RegularExpressions.Match)m).Groups;
                    if (!res.Any(r => r.Url.EndsWith(g[1].Value))) res.Add(new MediaLink { Name = g[2].Value, Url = "https://www.youtube.com/channel/" + g[1].Value });
                }
            }
        }
        catch { }
        return res;
    }
}
