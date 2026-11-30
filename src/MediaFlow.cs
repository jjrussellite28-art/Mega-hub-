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
    readonly Action<string> web;            // open a page in the built-in browser

    public MediaFlow(AppSettings s, HintBar hints, Action<Control> show, Action home, Action<string, string> play, Action<string> web)
    { this.s = s; this.hints = hints; this.show = show; this.home = home; this.play = play; this.web = web; }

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

    public void OpenTitle(Meta m, Action back) => Detail(m, back);
    void Detail(Meta m, Action back) { show(new TitleView(s, this, m, back, hints, play, web)); }

    void Streams(string name, string type, string id, Action back)
    {
        PickView? v = null;
        v = new PickView(s, name, "Streams from your add-ons.", false, back, it =>
        {
            var st = (StreamItem)it.Tag!;
            if (!string.IsNullOrEmpty(st.Url))
            {
                _ = Trakt.MarkWatched(s, type, id);
                _ = Task.Run(async () => { PlayerView.PendingSubs = await StremioAddons.Subtitles(s.Addons, type, id); Avalonia.Threading.Dispatcher.UIThread.Post(() => play(st.Url!, name)); });
            }
            else if (!string.IsNullOrEmpty(st.ExternalUrl)) web(st.ExternalUrl!);
            else if (!string.IsNullOrEmpty(st.InfoHash)) _ = ResolveTorrent(v!, st, type, id, name);
            else v!.Say("Nothing to play for this one.");
        }, hints);
        show(v);
        if (s.Addons.Count == 0) { v.SetItems(new(), "You have not added any add-ons yet. Add one in Media > Add-ons."); return; }
        _ = Task.Run(async () =>
        {
            v.Say("Asking your add-ons...");
            var list = await StremioAddons.Streams(s.Addons, type, id);
            v.SetItems(list.Select(x => new PickItem(x.Title, x.Source + (!string.IsNullOrEmpty(x.Url) ? "  ·  link" : !string.IsNullOrEmpty(x.ExternalUrl) ? "  ·  opens a website" : "  ·  torrent (needs debrid add-on)"), null, x)).ToList(), "No streams found for this title.");
        });
    }

    int addonTab;   // 0 installed, 1 official, 2 community
    static readonly string[] TabNames = { "Installed", "Official", "Community" };

    public void AddonList()
    {
        PickView? v = null;
        List<AddonInfo> community = new();
        bool loaded = false;

        void Fill()
        {
            v!.SetTitle("Add-ons  ·  " + TabNames[addonTab], addonTab == 0 ? "A turns one on or off, Y removes it." : "A adds one. Add-ons are links you choose yourself.");
            var l = new List<PickItem>();
            if (addonTab == 0)
            {
                l.Add(new PickItem("+ Add addon", "Paste an add-on address (stremio:// or https://)", null, "link"));
                foreach (var a in s.Addons)
                    l.Add(new PickItem(a.Name, (a.Enabled ? "ON" : "OFF") + (a.Badges().Length > 0 ? "   ·   " + a.Badges() : ""), null, a));
                v.SetItems(l);
            }
            else if (addonTab == 1)
            {
                foreach (var o in StremioAddons.Official) l.Add(Row(o));
                v.SetItems(l);
            }
            else
            {
                if (!loaded) { v.SetItems(new(), "Loading Stremio's public list..."); return; }
                v.SetItems(community.Select(Row).ToList(), "Could not load the list. Check your internet.");
            }
        }

        PickItem Row(AddonInfo x) => new(x.Name + (s.Addons.Any(a => a.Base == x.Base) ? "   (added)" : ""),
            string.Join(" · ", new[] { x.Streams ? "STREAMS" : null, x.Subs ? "SUBTITLES" : null, x.Catalog ? "LISTS" : null, x.NeedsDebrid ? "NEEDS DEBRID" : null }.Where(y => y != null)) + (x.Desc.Length > 0 ? "  —  " + x.Desc : ""), null, x);

        v = new PickView(s, "Add-ons", "", false, home, it =>
        {
            if (it.Tag is string) { v!.AskText("Paste the add-on address, then choose Done", async text => { await Install(v, text); Fill(); }); return; }
            if (it.Tag is AddonLink a) { a.Enabled = !a.Enabled; s.Save(); var keep = addonTab; Fill(); return; }
            if (it.Tag is AddonInfo x)
            {
                if (s.Addons.Any(y => y.Base == x.Base)) { v!.Say(x.Name + " is already added."); return; }
                s.Addons.Add(x.ToLink()); s.Save(); Fill(); v!.Say("Added " + x.Name + ".");
            }
        }, hints);
        v.OnX = () => { addonTab = (addonTab + 1) % 3; Fill(); if (addonTab == 2 && !loaded) _ = Task.Run(async () => { community = await StremioAddons.Collection(); loaded = true; Avalonia.Threading.Dispatcher.UIThread.Post(Fill); }); };
        v.OnY = () => { if (addonTab == 0 && v!.Current?.Tag is AddonLink a) { s.Addons.Remove(a); s.Save(); Fill(); } };
        v.SetCustomHints(("A", "Enter", "Open / add"), ("X", "X", "Installed / Official / Community"), ("Y", "Y", "Remove"), ("B", "Esc", "Back"));
        show(v); Fill();
    }

    async Task Install(PickView v, string text)
    {
        var b = StremioAddons.NormalizeBase(text);
        if (b == null) { v.Say("That is not a web address."); return; }
        v.Say("Checking the add-on...");
        var info = await StremioAddons.Manifest(b);
        if (info == null) { v.Say("Could not read that add-on. Check the address."); return; }
        if (s.Addons.Any(a => a.Base == b)) { v.Say(info.Name + " is already added."); return; }
        s.Addons.Add(info.ToLink()); s.Save(); v.Say("Added " + info.Name + ".");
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

    public void Tracker()
    {
        var v = new PickView(s, "My tracker", "Pick one to open it. Add titles with the Track button on a title page.", true, home, m => Detail((Meta)m.Tag!, Tracker), hints);
        show(v);
        v.SetItems(s.Tracked.Select(t =>
        {
            int n = t.Watched.Count;
            return new PickItem(t.Name, t.Type == "series" ? (n == 0 ? "Not started" : n + " watched") : (n > 0 ? "Watched" : "Movie"), t.Poster, new Meta(t.Id, t.Type, t.Name, t.Poster, null, null));
        }).ToList(), "Nothing tracked yet. Open a title and press Track.");
        v.SetCustomHints(("A", "Enter", "Open"), ("Y", "Y", "Import from Trakt"), ("B", "Esc", "Back"));
        v.OnY = async () =>
        {
            if (string.IsNullOrEmpty(s.TraktToken)) { v.Say("Sign in to Trakt first (Media > Trakt). Debrify can sync to Trakt too, so your shows come across."); return; }
            v.Say("Importing from Trakt...");
            int n = 0;
            foreach (var m in await Trakt.List(s, "history"))
                if (!s.Tracked.Any(x => x.Id == m.Id)) { s.Tracked.Add(new TrackedShow { Id = m.Id, Type = m.Type, Name = m.Name, Poster = m.Poster }); n++; }
            s.Save();
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { Tracker(); });
        };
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

    async Task ResolveTorrent(PickView v, StreamItem st, string type, string id, string name)
    {
        string? url = null; string note;
        if (!string.IsNullOrEmpty(s.RdToken)) { v.Say("Asking Real-Debrid..."); (url, note) = await Debrid.RdResolve(s.RdToken!, st.InfoHash!, st.FileIdx); }
        else if (!string.IsNullOrEmpty(s.TbToken)) { v.Say("Asking TorBox..."); (url, note) = await Debrid.TbResolve(s.TbToken!, st.InfoHash!, st.FileIdx); }
        else { v.Say("This one is a torrent. Connect Real-Debrid or TorBox in Media > Connections to play it."); return; }
        if (url == null) { v.Say(note); return; }
        _ = Trakt.MarkWatched(s, type, id);
        PlayerView.PendingSubs = await StremioAddons.Subtitles(s.Addons, type, id);
        Avalonia.Threading.Dispatcher.UIThread.Post(() => play(url, name));
    }

    // ---- Connections: your own accounts for the services below
    public void Connections()
    {
        PickView? v = null;
        void Fill()
        {
            string St(bool on) => on ? "Connected" : "Not connected. Press A to connect";
            v!.SetItems(new List<PickItem>
            {
                new("Real-Debrid", St(!string.IsNullOrEmpty(s.RdToken)), null, "rd"),
                new("TorBox", St(!string.IsNullOrEmpty(s.TbToken)), null, "tb"),
                new("Easynews", Easynews.Ready(s) ? "Connected" : "Not connected. Press A to connect (username, then password)", null, "en"),
                new("AllDebrid", "Coming later", null, "later"),
                new("Premiumize", "Coming later", null, "later"),
                new("PikPak", "Coming later", null, "later"),
                new("WebDAV", "Coming later", null, "later"),
                new("Jellyfin and Emby", "Coming later", null, "later"),
                new("Trakt", "Open Trakt in the Media tab", null, "later"),
            });
        }
        v = new PickView(s, "Connections", "Your own accounts. Keys stay on this PC. Press X to disconnect the selected one.", false, home, it =>
        {
            switch (it.Tag as string)
            {
                case "rd": v!.AskText("Paste your Real-Debrid API token, then Done", async x => { v.Say("Checking..."); var u = await Debrid.RdUser(x); if (u == null) { v.Say("Real-Debrid did not accept that token."); return; } s.RdToken = x; s.Save(); Fill(); v.Say("Connected as " + u + "."); }); break;
                case "tb": v!.AskText("Paste your TorBox API key, then Done", async x => { v.Say("Checking..."); var u = await Debrid.TbUser(x); if (u == null) { v.Say("TorBox did not accept that key."); return; } s.TbToken = x; s.Save(); Fill(); v.Say("Connected as " + u + "."); }); break;
                case "en":
                    v!.AskText("Easynews username, then Done", u => v.AskText("Easynews password, then Done", p => { s.EasynewsUser = u; s.EasynewsPass = p; s.Save(); Fill(); v.Say("Saved. It is checked when you search."); }));
                    break;
                default: v!.Say("Coming later."); break;
            }
        }, hints, null, "Disconnect");
        v.OnX = () =>
        {
            switch (v!.Current?.Tag as string) { case "rd": s.RdToken = null; break; case "tb": s.TbToken = null; break; case "en": s.EasynewsUser = null; s.EasynewsPass = null; break; }
            s.Save(); Fill();
        };
        show(v); Fill();
    }

    // ---- Easynews search
    public void EasynewsSearch()
    {
        PickView? v = null;
        v = new PickView(s, "Easynews", "Press Y to search. Uses your own Easynews account.", false, home, it =>
        {
            var e = (EnItem)it.Tag!;
            PlayerView.PendingArgs = new List<string> { "--http-header-fields=Authorization: " + Easynews.AuthHeader(s) };
            play(e.Url, e.Title);
        }, hints, async q =>
        {
            v!.Say("Searching Easynews...");
            var (items, note) = await Easynews.Search(s, q);
            v.SetItems(items.Select(i => new PickItem(i.Title, string.Join("  ·  ", new[] { i.Size, i.Detail }.Where(x => x.Length > 0)), null, i)).ToList(), note);
        });
        show(v);
        if (!Easynews.Ready(s)) v.SetItems(new(), "Not connected. Open Media > Connections and add your Easynews login.");
        else v.SetItems(new(), "Press Y and type what to look for.");
    }

    // turns a stream into something playable: a direct link, or a link made by your debrid account. url null = note says why
    public async Task<(string? url, string note)> Resolve(StreamItem st)
    {
        if (!string.IsNullOrEmpty(st.Url)) return (st.Url, "");
        if (string.IsNullOrEmpty(st.InfoHash)) return (null, "Nothing to play for this one.");
        if (!string.IsNullOrEmpty(s.RdToken)) return await Debrid.RdResolve(s.RdToken!, st.InfoHash!, st.FileIdx);
        if (!string.IsNullOrEmpty(s.TbToken)) return await Debrid.TbResolve(s.TbToken!, st.InfoHash!, st.FileIdx);
        return (null, "This one is a torrent. Connect Real-Debrid or TorBox in Media > Connections to play it.");
    }
}
