using Microsoft.Web.WebView2.Core;

namespace MegaHubPlus;

// Safety switches for the private browser: blocks ads and trackers, pop-ups, downloads and pages that are not https.
// The list of ad and tracker addresses is our own short list of well-known ones (nothing copied from another list).
public static class BrowserSafety
{
    public static AppSettings? S;

    static readonly HashSet<string> Hosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "doubleclick.net", "googlesyndication.com", "googleadservices.com", "adservice.google.com", "google-analytics.com", "googletagservices.com", "2mdn.net",
        "adnxs.com", "adsrvr.org", "advertising.com", "criteo.com", "criteo.net", "taboola.com", "outbrain.com", "revcontent.com", "mgid.com", "zemanta.com",
        "pubmatic.com", "rubiconproject.com", "openx.net", "casalemedia.com", "indexww.com", "amazon-adsystem.com", "adform.net", "smartadserver.com", "teads.tv",
        "exoclick.com", "exosrv.com", "juicyads.com", "trafficjunky.net", "trafficfactory.biz", "popads.net", "popcash.net", "propellerads.com", "adsterra.com",
        "clickadu.com", "hilltopads.net", "adcash.com", "bidvertiser.com", "yllix.com", "ero-advertising.com", "adspyglass.com", "ad-maven.com", "admaven.com",
        "scorecardresearch.com", "quantserve.com", "hotjar.com", "mouseflow.com", "fullstory.com", "crazyegg.com", "segment.io", "mixpanel.com", "amplitude.com",
        "branch.io", "appsflyer.com", "adjust.com", "moatads.com", "adsafeprotected.com", "doubleverify.com", "serving-sys.com", "bluekai.com", "demdex.net",
        "everesttech.net", "krxd.net", "agkn.com", "rlcdn.com", "tapad.com", "bidswitch.net", "sharethrough.com", "33across.com", "yieldmo.com", "media.net",
        "adroll.com", "perfectaudience.com", "ads-twitter.com", "analytics.twitter.com", "ads.linkedin.com", "px.ads.linkedin.com", "pixel.facebook.com", "ads.tiktok.com",
    };

    public static bool Blocks(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        var h = u.Host;
        while (true)
        {
            if (Hosts.Contains(h)) return true;
            int i = h.IndexOf('.'); if (i < 0 || h.IndexOf('.', i + 1) < 0) return false;
            h = h.Substring(i + 1);
        }
    }

    public static bool Ads => S?.BrowserBlockAds ?? true;
    public static bool Popups => S?.BrowserBlockPopups ?? true;
    public static bool Downloads => S?.BrowserBlockDownloads ?? true;
    public static bool HttpsOnly => S?.BrowserHttpsOnly ?? true;

    public static bool NotSecure(string url) =>
        HttpsOnly && url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !(Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.IsLoopback || u.Host.EndsWith(".localhost")));

    public static void Apply(CoreWebView2 w)
    {
        w.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        w.WebResourceRequested += (_, e) =>
        {
            if (!Ads || !Blocks(e.Request.Uri)) return;
            try { e.Response = w.Environment.CreateWebResourceResponse(null, 403, "Blocked", ""); } catch { }
        };
        w.DownloadStarting += (_, e) => { if (Downloads) e.Cancel = true; };
    }
}
