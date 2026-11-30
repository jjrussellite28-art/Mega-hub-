using Avalonia.Controls;

namespace MegaHubPlus;

// The screens behind the Media tab: browse movies/shows, pick an episode, list streams from your add-ons, play, manage add-ons.
public class MediaFlow
{
    readonly AppSettings s;
    readonly HintBar hints;
    readonly Action<Control> show;
    readonly Action home;           // back to the Media tab
    readonly Action<string, string> play;   // play a direct link (link, name)

    public MediaFlow(AppSettings s, HintBar hints, Action<Control> show, Action home, Action<string, string> play)
    { this.s = s; this.hints = hints; this.show = show; this.home = home; this.play = play; }

    public void Browse(string type)
    {
        PickView? v = null;
        string label = type == "movie" ? "Movies" : "Shows";
        v = new PickView(s, label, "Popular titles. Press Y to search.", true, home, m => Detail((Meta)m.Tag!, () => Browse(type)), hints,
            async q => { v!.Say("Searching..."); v.SetItems(ToItems(await StremioAddons.Catalog(type, q)), "No results."); });
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading...");
            var list = await StremioAddons.Catalog(type);
            v.SetItems(ToItems(list), "Could not load the catalogue. Check your internet connection.");
        });
    }

    static List<PickItem> ToItems(List<Meta> l) => l.Select(m => new PickItem(m.Name, m.Year ?? "", m.Poster, m)).ToList();

    void Detail(Meta m, Action back)
    {
        if (m.Type == "movie") { Streams(m.Name, m.Type, m.Id, back); return; }
        var v = new PickView(s, m.Name, "Pick an episode.", false, back, it => { var e = (Episode)it.Tag!; Streams($"{m.Name} S{e.Season}E{e.Number}", m.Type, e.Id, () => Detail(m, back)); }, hints);
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading episodes...");
            var (_, eps) = await StremioAddons.Detail(m.Type, m.Id);
            v.SetItems(eps.Select(e => new PickItem($"Season {e.Season}  ·  Episode {e.Number}", e.Title, null, e)).ToList(), "No episodes found.");
        });
    }

    void Streams(string name, string type, string id, Action back)
    {
        PickView? v = null;
        v = new PickView(s, name, "Streams from your add-ons.", false, back, it =>
        {
            var st = (StreamItem)it.Tag!;
            if (!string.IsNullOrEmpty(st.Url)) { _ = Trakt.MarkWatched(s, type, id); play(st.Url!, name); }
            else v!.Say("This one is a torrent. It needs an add-on that is set up with your debrid service, so it hands back a normal link.");
        }, hints);
        show(v);
        if (s.Addons.Count == 0) { v.SetItems(new(), "You have not added any add-ons yet. Add one in Media > Add-ons."); return; }
        _ = Task.Run(async () =>
        {
            v.Say("Asking your add-ons...");
            var list = await StremioAddons.Streams(s.Addons, type, id);
            v.SetItems(list.Select(x => new PickItem(x.Title, x.Source + (string.IsNullOrEmpty(x.Url) ? "  ·  torrent (needs debrid add-on)" : "  ·  link"), null, x)).ToList(), "No streams found for this title.");
        });
    }

    public void AddonList()
    {
        PickView? v = null;
        v = new PickView(s, "Add-ons", "Add-ons give your streams. Stremio keeps a public list of them. You choose what to add.", false, home, it =>
        {
            switch (it.Tag as string)
            {
                case "rec": AddonBrowse(true); break;
                case "all": AddonBrowse(false); break;
                case "mine": AddonMine(); break;
                case "link": v!.AskText("Paste the add-on address, then choose Done", async text => await Install(v, text)); break;
            }
        }, hints);
        show(v);
        v.SetItems(new List<PickItem>
        {
            new("Recommended", "Add-ons that give streams (from Stremio's public list)", null, "rec"),
            new("Community add-ons", "Everything on Stremio's public list", null, "all"),
            new("My add-ons (" + s.Addons.Count + ")", "Installed. X removes the selected one", null, "mine"),
            new("Add by link", "Paste an add-on address (stremio:// or https://)", null, "link"),
        });
    }

    async Task Install(PickView v, string text)
    {
        var b = StremioAddons.NormalizeBase(text);
        if (b == null) { v.Say("That is not a web address."); return; }
        v.Say("Checking the add-on...");
        var name = await StremioAddons.ManifestName(b);
        if (name == null) { v.Say("Could not read that add-on. Check the address."); return; }
        if (s.Addons.Any(a => a.Base == b)) { v.Say(name + " is already added."); return; }
        s.Addons.Add(new AddonLink { Name = name, Base = b }); s.Save(); v.Say("Added " + name + ".");
    }

    void AddonMine()
    {
        PickView? v = null;
        void Refresh() => v!.SetItems(s.Addons.Select(a => new PickItem(a.Name, a.Base, null, a)).ToList(), "No add-ons yet. Open Recommended or Community add-ons to add some.");
        v = new PickView(s, "My add-ons", "Press X to remove the selected one.", false, AddonList, _ => { }, hints, null, "Remove");
        v.OnX = () => { if (v!.Current?.Tag is AddonLink a) { s.Addons.Remove(a); s.Save(); Refresh(); } };
        show(v); Refresh();
    }

    void AddonBrowse(bool streamsOnly)
    {
        PickView? v = null;
        v = new PickView(s, streamsOnly ? "Recommended" : "Community add-ons", "Press A on one to add it.", false, AddonList, it =>
        {
            var a = (AddonInfo)it.Tag!;
            if (s.Addons.Any(x => x.Base == a.Base)) { v!.Say(a.Name + " is already added."); return; }
            s.Addons.Add(new AddonLink { Name = a.Name, Base = a.Base }); s.Save(); v!.Say("Added " + a.Name + ".");
        }, hints);
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading Stremio's list...");
            var l = await StremioAddons.Collection();
            if (streamsOnly) l = l.Where(x => x.Streams).ToList();
            v.SetItems(l.Select(x => new PickItem(x.Name, string.Join(" · ", new[] { x.Streams ? "streams" : null, x.Catalog ? "lists" : null, x.Subs ? "subtitles" : null }.Where(y => y != null)) + (x.Desc.Length > 0 ? "  —  " + x.Desc : ""), null, x)).ToList(), "Could not load the list. Check your internet.");
        });
    }

    public void TraktHome()
    {
        PickView? v = null;
        void Refresh()
        {
            var l = new List<PickItem>();
            if (!Trakt.Ready(s))
            {
                l.Add(new PickItem("Set Client ID", string.IsNullOrEmpty(s.TraktClientId) ? "From trakt.tv/oauth/applications" : "Saved", null, "id"));
                l.Add(new PickItem("Set Client Secret", string.IsNullOrEmpty(s.TraktSecret) ? "From the same page" : "Saved", null, "secret"));
            }
            else if (!Trakt.SignedIn(s)) l.Add(new PickItem("Sign in", "Shows a code to type on trakt.tv/activate", null, "signin"));
            else
            {
                l.Add(new PickItem("Watchlist", "Movies and shows you saved", null, "watchlist"));
                l.Add(new PickItem("Watched", "Recently watched", null, "history"));
                l.Add(new PickItem("Sign out", "Forget this sign-in", null, "signout"));
            }
            if (!Trakt.SignedIn(s) && Trakt.Ready(s)) l.Add(new PickItem("Change Client ID / Secret", "", null, "reset"));
            v!.SetItems(l);
        }
        v = new PickView(s, "Trakt", "Your watchlist and what you watched. You use your own free Trakt app.", false, home, it =>
        {
            switch (it.Tag as string)
            {
                case "id": v!.AskText("Paste your Client ID, then Done", x => { s.TraktClientId = x; s.Save(); Refresh(); }); break;
                case "secret": v!.AskText("Paste your Client Secret, then Done", x => { s.TraktSecret = x; s.Save(); Refresh(); }); break;
                case "reset": s.TraktClientId = null; s.TraktSecret = null; s.Save(); Refresh(); break;
                case "signout": s.TraktToken = null; s.Save(); Refresh(); break;
                case "signin": _ = SignIn(v!, Refresh); break;
                case "watchlist": case "history": TraktList((string)it.Tag!); break;
            }
        }, hints);
        show(v); Refresh();
    }

    async Task SignIn(PickView v, Action refresh)
    {
        v.Say("Contacting Trakt...");
        var d = await Trakt.StartDevice(s);
        if (d == null) { v.Say("Could not start sign-in. Check the Client ID."); return; }
        v.Say($"On your phone or PC open {d.Value.url} and type: {d.Value.code}   (waiting...)");
        var ok = await Trakt.WaitForApproval(s, d.Value.device, d.Value.interval, d.Value.expires, CancellationToken.None);
        Avalonia.Threading.Dispatcher.UIThread.Post(() => { refresh(); v.Say(ok ? "Signed in." : "Sign-in did not finish. Try again."); });
    }

    void TraktList(string what)
    {
        var v = new PickView(s, what == "history" ? "Watched" : "Watchlist", "Pick one to find streams.", true, TraktHome, m => Detail((Meta)m.Tag!, () => TraktList(what)), hints);
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading...");
            v.SetItems((await Trakt.List(s, what)).Select(m => new PickItem(m.Name, m.Year ?? "", m.Poster, m)).ToList(), "Nothing here yet.");
        });
    }
}
