using Avalonia.Controls;

namespace MegaHubPlus;

// YouTube tab: search, pick a video, watch in the built-in player (no account, no ads from the web page).
public static class YouTubeScreen
{
    static List<YtItem> last = new();
    static string lastQ = "";

    public static PickView Create(AppSettings s, Action back, Action<string, string> play0, HintBar hints)
    {
        // remember what you watched (newest first, 50 kept)
        void play(string u, string n)
        {
            s.YtHistory.RemoveAll(h => h.Url == u); s.YtHistory.Insert(0, new MediaLink { Name = n, Url = u });
            if (s.YtHistory.Count > 50) s.YtHistory.RemoveRange(50, s.YtHistory.Count - 50);
            s.Save(); play0(u, n);
        }
        MediaLink? current = null;   // the saved channel being looked at, so it can be removed
        PickView? v = null;
        YtDlp.Quality = s.YtQuality;
        void Title() => v!.SetTitle("YouTube", (YtDlp.Available ? "Y searches, or paste a channel or playlist link (it gets saved). X changes quality (now " + s.YtQuality + "p)." : "The YouTube part is not installed in this build."));
        bool showSaved = true;
        void Fill(string empty)
        {
            var l = new List<PickItem>();
            if (current != null) l.Add(new PickItem("Unsubscribe from " + current.Name, "Removes it from your saved list", null, "unsub"));
            if (showSaved) { l.Add(new PickItem("Latest from my subscriptions", s.YtSaved.Count == 0 ? "Paste a channel link first (Y) and it is saved" : s.YtSaved.Count + " saved channels", null, "feed")); l.Add(new PickItem("History", s.YtHistory.Count + " watched", null, "history")); }
            if (showSaved) l.AddRange(s.YtSaved.Select(c => new PickItem("★ " + c.Name, "Saved channel or playlist", null, c)));
            l.AddRange(last.Select(i => new PickItem(i.Title, i.Channel + (i.Length.Length > 0 ? "  ·  " + i.Length : ""), i.Thumb, i)));
            v!.SetItems(l, empty);
        }
        v = new PickView(s, "YouTube", "", true, back, it =>
            {
                if (it.Tag is string cmd)
                {
                    if (cmd == "unsub" && current != null) { s.YtSaved.RemoveAll(c => c.Url == current.Url); s.Save(); current = null; showSaved = true; last = new(); Fill("Press Y to search YouTube."); v!.Say("Unsubscribed."); }
                    else if (cmd == "feed") _ = Feed();
                    else if (cmd == "history") { showSaved = false; current = null; last = s.YtHistory.Select(h => new YtItem(h.Url.Contains("v=") ? h.Url.Substring(h.Url.IndexOf("v=") + 2) : h.Url, h.Name, "", null, 0)).ToList(); Fill("Nothing watched yet."); }
                    return;
                }
                if (it.Tag is MediaLink ml) { current = ml; _ = Open(ml.Url, ml.Name); return; }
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
        async Task Feed()
        {
            v!.Say("Loading your subscriptions...");
            showSaved = false; current = null;
            var lists = await Task.WhenAll(s.YtSaved.Take(12).Select(c => YtDlp.Listing(c.Url, 4)));
            var mix = new List<YtItem>();
            for (int r = 0; r < 4; r++) foreach (var l in lists) if (r < l.Count) mix.Add(l[r]);
            last = mix; Fill("Nothing found. Save a channel first by pasting its link with Y.");
        }
        async Task Open(string url, string? name)
        {
            v!.Say("Loading...");
            showSaved = false;
            last = await YtDlp.Listing(url, 40);
            if (last.Count > 0 && !url.Contains("/watch") && !s.YtSaved.Any(c => c.Url == url))
            {
                current = new MediaLink { Name = name ?? (last[0].Channel.Length > 0 ? last[0].Channel : url), Url = url }; s.YtSaved.Add(current); s.Save();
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
