using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

// SponsorBlock (sponsor.ajay.app, by Ajay Ramachandran; data CC BY-NC-SA 4.0): skips sponsor segments in YouTube videos.
// Only the first 4 characters of a hash of the video id are sent, so the server never learns which video you watch.
public static class SponsorBlock
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static string? VideoId(string url)
    {
        var i = url.IndexOf("youtube.com/watch?v=", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        var id = url.Substring(i + 20); var e = id.IndexOfAny(new[] { '&', '#' });
        if (e >= 0) id = id.Substring(0, e);
        return id.Length == 11 ? id : null;
    }

    public static async Task<List<(double start, double end)>> Segments(string videoId)
    {
        var res = new List<(double, double)>();
        try
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(videoId))).ToLowerInvariant().Substring(0, 4);
            var cats = Uri.EscapeDataString("[\"sponsor\",\"selfpromo\",\"interaction\"]");
            var json = await http.GetStringAsync($"https://sponsor.ajay.app/api/skipSegments/{hash}?categories={cats}");
            using var d = JsonDocument.Parse(json);
            foreach (var v in d.RootElement.EnumerateArray())
            {
                if (v.GetProperty("videoID").GetString() != videoId) continue;
                foreach (var sg in v.GetProperty("segments").EnumerateArray())
                {
                    var a = sg.GetProperty("segment");
                    res.Add((a[0].GetDouble(), a[1].GetDouble()));
                }
            }
        }
        catch { }
        return res.OrderBy(r => r.Item1).ToList();
    }
}
