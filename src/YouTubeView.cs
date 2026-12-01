using Avalonia.Controls;
using System.IO;

namespace MegaHubPlus;

// YouTube tab: search, pick a video, watch in the built-in player (no account, no ads from the web page).
public static class YouTubeScreen
{
    static List<YtItem> last = new();
    static string lastQ = "";

    public static PickView Create(AppSettings s, Action back, Action<string, string> play0, HintBar hints, Action<string>? web = null, Action<Control>? show = null, Action? openSite = null, Action? openGuest = null)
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
        YtDlp.Quality = s.YtQuality; YtDlp.Safe = s.YtSafe;
        Task<List<YtItem>> Post(Task<List<YtItem>> tk) => s.DeArrow ? tk.ContinueWith(x => DeArrow.Apply(x.Result)).Unwrap() : tk;
        var filters = new (string name, string sp)[] { ("Any", ""), ("Under 4 min", "EgQQARgB"), ("4 to 20 min", "EgQQARgD"), ("Over 20 min", "EgQQARgC"), ("This week", "EgQIAxAB"), ("Newest first", "CAI%253D"), ("Most viewed", "CAM%253D") };
        int fi = 0;
        void Title() => v!.SetTitle("YouTube", (YtDlp.Available ? "Y searches, or paste a channel or playlist link (it gets saved). X changes quality (now " + s.YtQuality + "p)." : "The YouTube part is not installed in this build."));
        bool showSaved = true;
        void Fill(string empty)
        {
            var l = new List<PickItem>();
            if (current != null) l.Add(new PickItem("Group: " + (string.IsNullOrEmpty(current.Group) ? "none" : current.Group), "A changes the group of this channel", null, "group"));
            if (current != null) l.Add(new PickItem("Unsubscribe from " + current.Name, "Removes it from your saved list", null, "unsub"));
            if (showSaved && openSite != null) l.Add(new PickItem("YouTube Website", "The official youtube.com inside Mega Hub +", null, "mode:web"));
            if (showSaved && openGuest != null) l.Add(new PickItem("Guest Browse", "Public videos without signing in, Watch later, paste a link", null, "mode:guest"));
            if (showSaved) { l.Add(new PickItem("Latest from my subscriptions", s.YtSaved.Count == 0 ? "Paste a channel link first (Y) and it is saved" : s.YtSaved.Count + " saved channels", null, "feed")); foreach (var gname in s.YtSaved.Select(c => c.Group).Where(g => !string.IsNullOrEmpty(g)).Distinct()) l.Add(new PickItem("Feed: " + gname, s.YtSaved.Count(c => c.Group == gname) + " channels", null, "feed:" + gname));
                l.Add(new PickItem("Watch later", s.YtLater.Count + " saved. LB adds the video you are on.", null, "later")); l.Add(new PickItem("History", s.YtHistory.Count + " watched", null, "history")); }
            if (showSaved) l.AddRange(s.YtSaved.Select(c => new PickItem("★ " + c.Name, "Saved channel or playlist", null, c)));
            l.AddRange(last.Select(i => new PickItem(i.Title, i.Channel + (i.Length.Length > 0 ? "  ·  " + i.Length : ""), i.Thumb, i)));
            v!.SetItems(l, empty);
        }
        v = new PickView(s, "YouTube", "", true, back, it =>
            {
                if (it.Tag is string cmd)
                {
                    if (cmd == "mode:web") openSite?.Invoke();
                    else if (cmd == "mode:guest") openGuest?.Invoke();
                    else if (cmd == "unsub" && current != null) { s.YtSaved.RemoveAll(c => c.Url == current.Url); s.Save(); current = null; showSaved = true; last = new(); Fill("Press Y to search YouTube."); v!.Say("Unsubscribed."); }
                    else if (cmd == "group" && current != null)
                    {
                        var gs = new[] { "", "Favorites", "News", "Music", "Gaming", "Learning" };
                        current.Group = gs[(Array.IndexOf(gs, current.Group ?? "") + 1) % gs.Length]; s.Save(); Fill("");
                    }
                    else if (cmd.StartsWith("feed")) _ = Feed(cmd.Length > 5 ? cmd.Substring(5) : null);
                    else if (cmd == "later") { showSaved = false; current = null; last = s.YtLater.Select(h => new YtItem(h.Url.Contains("v=") ? h.Url.Substring(h.Url.IndexOf("v=") + 2) : h.Url, h.Name, "", null, 0)).ToList(); Fill("Watch later is empty. Press LB on a video to add it."); }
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
                if (File.Exists(q.Trim('"')))
                {
                    var imp = SubImport.Read(q.Trim('"')); int added = 0;
                    foreach (var c in imp) if (!s.YtSaved.Any(x => x.Url == c.Url)) { s.YtSaved.Add(c); added++; }
                    s.Save(); showSaved = true; Fill("Press Y to search YouTube."); v!.Say("Imported " + added + " channels."); return;
                }
                v!.Say("Searching...");
                showSaved = false;
                lastQ = q;
                last = await Post(fi == 0 ? YtDlp.Search(q, 24) : YtDlp.SearchFiltered(q, filters[fi].sp, 24));
                Fill("Nothing found, or the search could not run.");
            });
        async Task Feed(string? group = null)
        {
            v!.Say("Loading your subscriptions...");
            showSaved = false; current = null;
            var lists = await Task.WhenAll(s.YtSaved.Where(c => group == null || c.Group == group).Take(12).Select(c => YtDlp.Listing(c.Url, 4)));
            var mix = new List<YtItem>();
            for (int r = 0; r < 4; r++) foreach (var l in lists) if (r < l.Count) mix.Add(l[r]);
            last = mix; Fill("Nothing found. Save a channel first by pasting its link with Y.");
        }
        async Task Open(string url, string? name)
        {
            v!.Say("Loading...");
            showSaved = false;
            last = await Post(YtDlp.Listing(url, 40));
            if (last.Count > 0 && !url.Contains("/watch") && !s.YtSaved.Any(c => c.Url == url))
            {
                current = new MediaLink { Name = name ?? (last[0].Channel.Length > 0 ? last[0].Channel : url), Url = url }; s.YtSaved.Add(current); s.Save();
            }
            Fill("Nothing found at that link.");
        }
        v.Landscape = true;
        v.OnLb = () =>
        {
            if (v!.Current?.Tag is YtItem y && !s.YtLater.Any(x => x.Url == y.Url)) { s.YtLater.Insert(0, new MediaLink { Name = y.Title, Url = y.Url }); s.Save(); v.Say("Added to Watch later."); }
        };
        v.OnRb = () =>
        {
            fi = (fi + 1) % filters.Length;
            if (lastQ.Length > 0 && !showSaved) { var q0 = lastQ; v!.Say("Filter: " + filters[fi].name + ". Searching..."); _ = Task.Run(async () => { last = await Post(fi == 0 ? YtDlp.Search(q0, 24) : YtDlp.SearchFiltered(q0, filters[fi].sp, 24)); Fill("Nothing found with that filter."); }); }
            else v!.Say("Search filter: " + filters[fi].name + ". It is used on your next search.");
        };
        v.OnStart = () =>
        {
            if (v!.Current?.Tag is not YtItem y) return;
            PickView? cv = null;
            cv = new PickView(s, y.Title, "Comments (read only). A shows the whole comment.", false, () => show?.Invoke(v!), it => { if (it.Tag is string u) { web?.Invoke(u); return; } cv!.Say(it.Tag as string ?? ""); }, hints);
            cv.SetCustomHints(("A", "Enter", "Read"), ("B", "Esc", "Back"));
            show?.Invoke(cv); cv.Say("Loading comments... this can take a minute.");
            _ = Task.Run(async () =>
            {
                var cm = await YtDlp.Comments(y.Url, 40);
                var rows = new List<PickItem> { new("Open this video on youtube.com", "In the built-in web browser", null, y.Url) };
                rows.AddRange(cm.Select(c => new PickItem(c.who + "   ♥ " + c.likes, c.text.Replace("\n", " "), null, c.text)));
                cv.SetItems(rows, "No comments found, or they are turned off.");
            });
        };
        v.OnX = () => { s.YtQuality = s.YtQuality switch { 720 => 1080, 1080 => 1440, 1440 => 2160, _ => 720 }; YtDlp.Quality = s.YtQuality; s.Save(); Title(); };
        v.SetCustomHints(("A", "Enter", "Watch"), ("Y", "Y", "Search"), ("X", "X", "Quality"), ("LB", "PageUp", "Watch later"), ("RB", "PageDown", "Filter"), ("≡", "S", "Comments"), ("B", "Esc", "Back"));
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
