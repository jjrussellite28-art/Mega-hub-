using Avalonia.Controls;

namespace MegaHubPlus;

// YouTube tab: search, pick a video, watch in the built-in player (no account, no ads from the web page).
public static class YouTubeScreen
{
    static List<YtItem> last = new();
    static string lastQ = "";

    public static PickView Create(AppSettings s, Action back, Action<string, string> play, HintBar hints)
    {
        PickView? v = null;
        YtDlp.Quality = s.YtQuality;
        void Title() => v!.SetTitle("YouTube", (YtDlp.Available ? "Y searches, or paste a channel or playlist link (it gets saved). X changes quality (now " + s.YtQuality + "p)." : "The YouTube part is not installed in this build."));
        bool showSaved = true;
        void Fill(string empty)
        {
            var l = new List<PickItem>();
            if (showSaved) l.AddRange(s.YtSaved.Select(c => new PickItem("★ " + c.Name, "Saved channel or playlist", null, c)));
            l.AddRange(last.Select(i => new PickItem(i.Title, i.Channel + (i.Length.Length > 0 ? "  ·  " + i.Length : ""), i.Thumb, i)));
            v!.SetItems(l, empty);
        }
        v = new PickView(s, "YouTube", "", true, back, it =>
            {
                if (it.Tag is MediaLink ml) { _ = Open(ml.Url, ml.Name); return; }
                var i = (YtItem)it.Tag!; play(i.Url, i.Title);
            }, hints,
            async q =>
            {
                q = q.Trim();
                if (q.StartsWith("http", StringComparison.OrdinalIgnoreCase)) { await Open(q, null); return; }
                v!.Say("Searching...");
                showSaved = false;
                last = await YtDlp.Search(q, 24); lastQ = q;
                Fill("Nothing found, or the search could not run.");
            });
        async Task Open(string url, string? name)
        {
            v!.Say("Loading...");
            showSaved = false;
            last = await YtDlp.Listing(url, 40);
            if (last.Count > 0 && !url.Contains("/watch") && !s.YtSaved.Any(c => c.Url == url))
            {
                s.YtSaved.Add(new MediaLink { Name = name ?? (last[0].Channel.Length > 0 ? last[0].Channel : url), Url = url }); s.Save();
            }
            Fill("Nothing found at that link.");
        }
        v.Landscape = true;
        v.OnX = () => { s.YtQuality = s.YtQuality switch { 720 => 1080, 1080 => 1440, 1440 => 2160, _ => 720 }; YtDlp.Quality = s.YtQuality; s.Save(); Title(); };
        v.SetCustomHints(("A", "Enter", "Watch"), ("Y", "Y", "Search"), ("X", "X", "Quality"), ("B", "Esc", "Back"));
        Title();
        Fill("Press Y to search YouTube.");
        if (last.Count == 0 && YtDlp.Available)
        {
            v.Say("Loading trending...");
            _ = Task.Run(async () => { last = await YtDlp.Search("trending videos today", 24); Fill("Press Y to search YouTube."); });
        }
        return v;
    }
}
