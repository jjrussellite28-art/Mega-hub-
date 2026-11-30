using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MegaHubPlus;

public record EnItem(string Title, string Size, string Detail, string Url);

// Easynews (your own paid Usenet account). Search the files and play them as ordinary links.
static class Easynews
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static bool Ready(AppSettings s) => !string.IsNullOrEmpty(s.EasynewsUser) && !string.IsNullOrEmpty(s.EasynewsPass);
    public static string AuthHeader(AppSettings s) => "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(s.EasynewsUser + ":" + s.EasynewsPass));

    static string? Str(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) ? (v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()) : null;

    static string Pretty(long b) => b <= 0 ? "" : b >= 1L << 30 ? (b / (double)(1L << 30)).ToString("0.0") + " GB" : (b / (double)(1L << 20)).ToString("0") + " MB";

    public static async Task<(List<EnItem> items, string note)> Search(AppSettings s, string query)
    {
        var res = new List<EnItem>();
        try
        {
            var url = "https://members.easynews.com/2.0/search/solr-search/?fly=2&sb=1&pby=60&pno=1&u=1&chxu=1&chxgx=1&st=basic&gps=" + Uri.EscapeDataString(query) +
                      "&vv=1&safeO=0&s1=relevance&s1d=-&s2=dsize&s2d=-&s3=dtime&s3d=-&fty%5B%5D=VIDEO";
            var r = new HttpRequestMessage(HttpMethod.Get, url);
            r.Headers.Authorization = AuthenticationHeaderValue.Parse(AuthHeader(s));
            using var resp = await http.SendAsync(r);
            if ((int)resp.StatusCode == 401) return (res, "Easynews did not accept your username or password.");
            var txt = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode) return (res, "Easynews said " + (int)resp.StatusCode + ".");
            using var d = JsonDocument.Parse(txt);
            var root = d.RootElement;
            string down = Str(root, "downURL") ?? "https://members.easynews.com/dl";
            string farm = Str(root, "dlFarm") ?? "auto", port = Str(root, "dlPort") ?? "443";
            if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return (res, "No results.");
            foreach (var f in data.EnumerateArray())
            {
                var hash = Str(f, "0") ?? Str(f, "hash"); var name = Str(f, "10") ?? Str(f, "fn"); var ext = Str(f, "11") ?? Str(f, "extension") ?? "";
                if (hash == null || name == null) continue;
                long size = f.TryGetProperty("rawSize", out var rs) && rs.ValueKind == JsonValueKind.Number ? rs.GetInt64() : 0;
                var runtime = Str(f, "14") ?? Str(f, "runtime") ?? "";
                var res2 = Str(f, "fullres") ?? "";
                var langs = f.TryGetProperty("alangs", out var al) && al.ValueKind == JsonValueKind.Array ? string.Join(", ", al.EnumerateArray().Select(x => x.GetString())) : "";
                var link = $"{down}/{farm}/{port}/{hash}{ext}/{Uri.EscapeDataString(name + ext)}";
                var detail = string.Join("  ·  ", new[] { res2, runtime, langs }.Where(x => !string.IsNullOrEmpty(x)));
                res.Add(new EnItem(name, Pretty(size), detail, link));
            }
        }
        catch (Exception ex) { AppLog.Write("easynews: " + ex.Message); return (res, "Could not reach Easynews."); }
        return (res, res.Count == 0 ? "No results." : "");
    }
}
