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
        void Title() => v!.SetTitle("YouTube", (YtDlp.Available ? "Y searches. X changes quality (now " + s.YtQuality + "p)." : "The YouTube part is not installed in this build."));
        void Fill(string empty) => v!.SetItems(last.Select(i => new PickItem(i.Title, i.Channel + (i.Length.Length > 0 ? "  ·  " + i.Length : ""), i.Thumb, i)).ToList(), empty);
        v = new PickView(s, "YouTube", "", true, back, it => { var i = (YtItem)it.Tag!; play(i.Url, i.Title); }, hints,
            async q =>
            {
                v!.Say("Searching...");
                last = await YtDlp.Search(q, 24); lastQ = q;
                Fill("Nothing found, or the search could not run.");
            });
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
