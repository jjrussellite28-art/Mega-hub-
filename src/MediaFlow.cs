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
    public Action<string, string, Func<string, bool>>? WebSite;   // open a site full screen, locked to that site (url, label, allowed addresses)
    public Action<string, Action, Func<string, bool>>? WebScan;   // opens a page and reads its text until the key is found
    readonly Action<string, Action>? webThen;   // same, and Back returns to the screen you came from

    public MediaFlow(AppSettings s, HintBar hints, Action<Control> show, Action home, Action<string, string> play, Action<string> web, Action<string, Action>? webThen = null)
    { this.s = s; this.hints = hints; this.show = show; this.home = home; this.play = play; this.web = web; this.webThen = webThen; }

    public void Browse(string type)
    {
        PickView? v = null;
        string label = type == "movie" ? "Movies" : "Shows";
        Task<List<Meta>> Fetch(string q) => s.UseTmdbCatalog && !string.IsNullOrEmpty(s.TmdbKey) ? Tmdb.Catalog(s.TmdbKey!, type, q) : StremioAddons.Catalog(type, q);
        string Src() => s.UseTmdbCatalog && !string.IsNullOrEmpty(s.TmdbKey) ? "TMDB" : "Cinemeta";
        v = new PickView(s, label, "Popular titles from " + Src() + ". Y searches. X switches the catalogue.", true, home, m => Detail((Meta)m.Tag!, () => Browse(type)), hints,
            async q => { v!.Say("Searching..."); v.SetItems(ToItems(await Fetch(q)), "No results."); });
        v.OnX = () =>
        {
            if (string.IsNullOrEmpty(s.TmdbKey)) { v!.Say("Add your TMDB key first (Media > Connections)."); return; }
            s.UseTmdbCatalog = !s.UseTmdbCatalog; s.Save(); Browse(type);
        };
        v.SetCustomHints(("A", "Enter", "Open"), ("Y", "Y", "Search"), ("X", "X", "Catalogue: " + Src()), ("B", "Esc", "Back"));
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Loading...");
            var list = await Fetch("");
            v.SetItems(ToItems(list), "Could not load the catalogue. Check your internet connection.");
        });
    }

    // search from the Media home: movies and shows together
    public void SearchTitles(string q)
    {
        PickView? v = null;
        Task<List<Meta>> Fetch(string t) => s.UseTmdbCatalog && !string.IsNullOrEmpty(s.TmdbKey) ? Tmdb.Catalog(s.TmdbKey!, t, q) : StremioAddons.Catalog(t, q);
        v = new PickView(s, "Search: " + q, "Movies and shows.", true, home, m => Detail((Meta)m.Tag!, () => SearchTitles(q)), hints);
        v.SetCustomHints(("A", "Enter", "Open"), ("B", "Esc", "Back"));
        show(v);
        _ = Task.Run(async () =>
        {
            v.Say("Searching...");
            var a = await Task.WhenAll(Fetch("movie"), Fetch("series"));
            v.SetItems(ToItems(a[0].Concat(a[1]).ToList()), "No results.");
            v.Say("");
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
                    l.Add(new PickItem(a.Name, (a.Enabled ? "● ON" : "○ OFF") + (a.Badges().Length > 0 ? "   ·   " + a.Badges() : ""), null, a));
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
            string.Join(" · ", new[] { x.Streams ? "▶ STREAMS" : null, x.Subs ? "💬 SUBTITLES" : null, x.Catalog ? "☰ LISTS" : null, x.NeedsDebrid ? "🔑 NEEDS DEBRID" : null }.Where(y => y != null)) + (x.Desc.Length > 0 ? "  —  " + x.Desc : ""), null, x);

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
                l.Add(new PickItem("1.  Open trakt.tv to make your app", "Press A. Log in, press New Application, name it Mega Hub +, redirect uri urn:ietf:wg:oauth:2.0:oob", null, "open"));
                l.Add(new PickItem("2.  Set Client ID", string.IsNullOrEmpty(s.TraktClientId) ? "From trakt.tv/oauth/applications" : "Saved", null, "id"));
                l.Add(new PickItem("3.  Set Client Secret", string.IsNullOrEmpty(s.TraktSecret) ? "From the same page" : "Saved", null, "secret"));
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
                case "open": if (webThen != null) webThen("https://trakt.tv/oauth/applications", TraktHome); else web("https://trakt.tv/oauth/applications"); break;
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

    // ---- Jellyfin / Emby
    public void JellyfinHome()
    {
        if (string.IsNullOrEmpty(s.JfToken)) { Connections(); return; }
        var v = new PickView(s, "Jellyfin / Emby", "Your own media server.", true, home, it =>
        {
            var l = (LibItem)it.Tag!;
            if (l.Kind == "Series") JellyfinEpisodes(l);
            else { PlayerView.PendingSubs = new List<string>(); play(Jellyfin.StreamUrl(s, l.Id), l.Name); }
        }, hints);
        show(v); v.Say("Loading...");
        _ = Task.Run(async () => v.SetItems((await Jellyfin.Library(s)).Select(l => new PickItem(l.Name, l.Note, l.Image, l)).ToList(), "Nothing found, or the server could not be reached."));
    }

    void JellyfinEpisodes(LibItem series)
    {
        var v = new PickView(s, series.Name, "Pick an episode.", false, JellyfinHome, it => { var l = (LibItem)it.Tag!; play(Jellyfin.StreamUrl(s, l.Id), series.Name + "  ·  " + l.Name); }, hints);
        show(v); v.Say("Loading...");
        _ = Task.Run(async () => v.SetItems((await Jellyfin.Episodes(s, series.Id)).Select(l => new PickItem(l.Name, l.Note, null, l)).ToList(), "No episodes found."));
    }

    // ---- WebDAV
    public void DavBrowse(string? url = null, Action? up = null)
    {
        if (string.IsNullOrEmpty(s.DavUrl)) { Connections(); return; }
        url ??= s.DavUrl!;
        var v = new PickView(s, "WebDAV", url, false, up ?? home, it =>
        {
            var l = (LibItem)it.Tag!;
            if (l.Kind == "Folder") DavBrowse(l.Url, () => DavBrowse(url, up));
            else
            {
                var h = Dav.Header(s);
                if (h != null) PlayerView.PendingArgs = new List<string> { "--http-header-fields=Authorization: " + h };
                play(l.Url!, l.Name);
            }
        }, hints);
        show(v); v.Say("Loading...");
        _ = Task.Run(async () => v.SetItems((await Dav.List(s, url)).Select(l => new PickItem(l.Name, l.Note, null, l)).ToList(), "Empty, or the server could not be reached."));
    }

    // ---- Live TV
    public void LiveTv()
    {
        PickView? v = null; List<LibItem> all = new();
        void Fill(string q) => v!.SetItems(all.Where(c => q.Length == 0 || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || c.Note.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(300).Select(c => new PickItem(c.Name, c.Note, null, c)).ToList(), "No channels. Check the playlist link in Connections.");
        v = new PickView(s, "Live TV", "Y searches your channels.", false, home, it => { var c = (LibItem)it.Tag!; play(c.Url!, c.Name); }, hints, async q => { Fill(q); await Task.CompletedTask; });
        show(v);
        if (string.IsNullOrEmpty(s.IptvUrl)) { Connections(); return; }
        v.Say("Loading channels...");
        _ = Task.Run(async () => { all = await Iptv.Load(s.IptvUrl!); Fill(""); });
    }

    public void Tracker()
    {
        var v = new PickView(s, "Continue watching", "Your tracked shows. Pick one to open it. Add titles with Track on a title page.", true, home, m => Detail((Meta)m.Tag!, Tracker), hints);
        show(v);
        v.SetCustomHints(("A", "Enter", "Open"), ("Y", "Y", "Import from Trakt"), ("B", "Esc", "Back"));
        v.OnY = async () =>
        {
            if (string.IsNullOrEmpty(s.TraktToken)) { v.Say("Sign in to Trakt first (Media > Trakt). Debrify can sync to Trakt too, so your shows come across."); return; }
            v.Say("Importing from Trakt...");
            foreach (var m in await Trakt.List(s, "history"))
                if (!s.Tracked.Any(x => x.Id == m.Id)) s.Tracked.Add(new TrackedShow { Id = m.Id, Type = m.Type, Name = m.Name, Poster = m.Poster });
            s.Save();
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { Tracker(); });
        };
        if (s.Tracked.Count == 0) { v.SetItems(new List<PickItem>(), "Nothing tracked yet. Open a title and press Track."); return; }
        v.Say("Checking what is next...");
        _ = Task.Run(async () =>
        {
            var items = new List<PickItem>();
            foreach (var t in s.Tracked.ToList())
            {
                string note = t.Type == "series" ? "Not started" : (t.Watched.Count > 0 ? "Watched" : "Movie");
                if (t.Type == "series")
                {
                    var tm = await StremioAddons.FullMeta("series", t.Id);
                    var next = tm?.Episodes.FirstOrDefault(e => !t.Watched.Contains(e.Id));
                    if (next != null) note = (t.Watched.Count > 0 ? "Next: " : "Start: ") + $"S{next.Season:00}E{next.Number:00}";
                    else if (tm != null && t.Watched.Count > 0) note = "Caught up";
                }
                items.Add(new PickItem(t.Name, note, t.Poster, new Meta(t.Id, t.Type, t.Name, t.Poster, null, null)));
            }
            // shows with something to watch come first
            items = items.OrderBy(i => i.Note.StartsWith("Next") ? 0 : i.Note.StartsWith("Start") ? 1 : 2).ToList();
            v.SetItems(items, "Nothing tracked yet.");
        });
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

    bool On(string k, string? tok) => !string.IsNullOrEmpty(tok) && !s.OffServices.Contains(k);
    string Sw(string k, string? tok) => string.IsNullOrEmpty(tok) ? "Not connected. Press A to connect" : (s.OffServices.Contains(k) ? "Connected  ·  ○ OFF (Y turns on)" : "Connected  ·  ● ON (Y turns off)");

    async Task ResolveTorrent(PickView v, StreamItem st, string type, string id, string name)
    {
        string? url = null; string note;
        if (On("rd", s.RdToken)) { v.Say("Asking Real-Debrid..."); (url, note) = await Debrid.RdResolve(s.RdToken!, st.InfoHash!, st.FileIdx); }
        else if (On("tb", s.TbToken)) { v.Say("Asking TorBox..."); (url, note) = await Debrid.TbResolve(s.TbToken!, st.InfoHash!, st.FileIdx); }
        else if (On("ad", s.AdToken)) { v.Say("Asking AllDebrid..."); (url, note) = await Debrid.AdResolve(s.AdToken!, st.InfoHash!, st.FileIdx); }
        else if (On("pm", s.PmToken)) { v.Say("Asking Premiumize..."); (url, note) = await Debrid.PmResolve(s.PmToken!, st.InfoHash!, st.FileIdx); }
        else if (!string.IsNullOrEmpty(s.PpToken)) { v.Say("Asking PikPak..."); (url, note) = await PikPak.Resolve(s, st.InfoHash!); }
        else { v.Say("This one is a torrent. Connect a debrid service in Media > Connections to play it."); return; }
        if (url == null) { v.Say(note); return; }
        _ = Trakt.MarkWatched(s, type, id);
        PlayerView.PendingSubs = await StremioAddons.Subtitles(s.Addons, type, id);
        Avalonia.Threading.Dispatcher.UIThread.Post(() => play(url, name));
    }


    // one screen per Debrid-style service: open the site inside Mega Hub +, find the key, paste it here. Same steps for every service.
    static async Task<string?> TmdbCheck(string key)
    {
        try { using var h = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) }; var r = await h.GetAsync("https://api.themoviedb.org/3/configuration?api_key=" + Uri.EscapeDataString(key)); return r.IsSuccessStatusCode ? "your TMDB account" : null; }
        catch { return null; }
    }

    void Guide(string name, string url, string where, Func<string, Task<string?>> check, Action<string> save, string? pattern = null)
    {
        PickView? g = null;
        g = new PickView(s, "Connect " + name, "How to get your API key. Everything happens inside Mega Hub +.", false, Connections, it =>
        {
            switch (it.Tag as string)
            {
                case "auto" when WebScan != null && pattern != null:
                    {
                        bool done = false;
                        WebScan(url, () => Guide(name, url, where, check, save, pattern), txt =>
                        {
                            if (done) return true;
                            var mm = System.Text.RegularExpressions.Regex.Match(txt, pattern);
                            if (!mm.Success) return false;
                            done = true; var key = mm.Value;
                            _ = Task.Run(async () =>
                            {
                                var u = await check(key);
                                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                                {
                                    if (u == null) { done = false; return; }
                                    save(key); s.Save(); Notices.Add(name + " connected", "Connected as " + u + ". Your key was found on the page and saved on this PC only."); Connections();
                                });
                            });
                            return true;
                        });
                        break;
                    }
                case "open": if (webThen != null) webThen(url, () => Guide(name, url, where, check, save, pattern)); else web(url); break;
                case "paste":
                    g!.AskText("Paste your " + name + " API key, then Done", async x =>
                    {
                        x = x.Trim(); g.Say("Checking...");
                        var u = await check(x);
                        if (u == null) { g.Say(name + " did not accept that key. Check you copied all of it."); return; }
                        save(x); s.Save(); g.Say("Connected as " + u + "."); Connections();
                    });
                    break;
                default: g!.Say("Do the steps in order: 1 then 4."); break;
            }
        }, hints);
        var steps = new List<PickItem>();
        if (pattern != null && WebScan != null) steps.Add(new("AUTO  Connect for me", "Press A and log in on the page. Your key is found and saved by itself", null, "auto"));
        steps.Add(new((pattern != null && WebScan != null ? "OR  " : "1.  ") + "Open " + new Uri(url).Host + (pattern != null ? " yourself" : ""), "Press A. The page opens here in Mega Hub +", null, "open"));
        steps.Add(new("2.  Log in if it asks", where, null, "info"));
        steps.Add(new("3.  Copy the key", "Select it and press Ctrl+C. With the pad: X opens the keyboard, tap Ctrl then C", null, "info"));
        steps.Add(new("4.  Paste it here", "Press A, then Ctrl+V (pad keyboard: Ctrl then V), then Done", null, "paste"));
        g.SetItems(steps);
        show(g);
    }

    // Easynews has no key: sign up on their site, then type your own username and password here
    void EasyGuide()
    {
        PickView? g = null;
        g = new PickView(s, "Connect Easynews", "Easynews is a paid service. Sign up on their site, then enter your login here.", false, Connections, it =>
        {
            switch (it.Tag as string)
            {
                case "open": if (webThen != null) webThen("https://www.easynews.com", EasyGuide); else web("https://www.easynews.com"); break;
                case "enter":
                    g!.AskText("Easynews username, then Done", u => g.AskText("Easynews password, then Done", p => { s.EasynewsUser = u; s.EasynewsPass = p; s.Save(); Notices.Add("Easynews saved", "It is checked when you search."); Connections(); }));
                    break;
                default: g!.Say("Do the steps in order."); break;
            }
        }, hints);
        g.SetItems(new List<PickItem>
        {
            new("1.  Open easynews.com", "Press A. Sign up or log in on their site (this browser forgets everything when you leave)", null, "open"),
            new("2.  Enter your login here", "Press A: username, then password. It stays on this PC only", null, "enter"),
        });
        show(g);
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
                new((string.IsNullOrEmpty(s.RdToken) ? "○  " : "✔  ") + "Real-Debrid", Sw("rd", s.RdToken), null, "rd"),
                new((string.IsNullOrEmpty(s.TbToken) ? "○  " : "✔  ") + "TorBox", Sw("tb", s.TbToken), null, "tb"),
                new("Easynews", Easynews.Ready(s) ? "Connected" : "Not connected. Press A to connect (username, then password)", null, "en"),
                new((string.IsNullOrEmpty(s.AdToken) ? "○  " : "✔  ") + "AllDebrid", Sw("ad", s.AdToken), null, "ad"),
                new((string.IsNullOrEmpty(s.PmToken) ? "○  " : "✔  ") + "Premiumize", Sw("pm", s.PmToken) + "  (cached only)", null, "pm"),
                new("PikPak (experimental)", string.IsNullOrEmpty(s.PpToken) ? "Not connected. Press A (email, then password)" : "Connected as " + s.PpUser, null, "pp"),
                new("WebDAV", string.IsNullOrEmpty(s.DavUrl) ? "Not connected. Press A (address, username, password)" : "Connected. Open it from the Media tab", null, "dav"),
                new("Jellyfin and Emby", string.IsNullOrEmpty(s.JfToken) ? "Not connected. Press A (address, username, password)" : "Connected. Open it from the Media tab", null, "jf"),
                new("Live TV (IPTV)", string.IsNullOrEmpty(s.IptvUrl) ? "Not set. Press A and paste your M3U playlist link" : "Playlist saved. Open Live TV from the Media tab", null, "iptv"),
                new((string.IsNullOrEmpty(s.TmdbKey) ? "○  " : "✔  ") + "TMDB (studios and networks)", string.IsNullOrEmpty(s.TmdbKey) ? "Not set. Press A and paste your own free TMDB API key" : "Connected", null, "tmdb"),
                new("Trakt", "Open Trakt in the Media tab", null, "later"),
            });
        }
        v = new PickView(s, "Connections", "Your own accounts. Keys stay on this PC. Press X to disconnect the selected one.", false, home, it =>
        {
            switch (it.Tag as string)
            {
                case "rd": Guide("Real-Debrid", "https://real-debrid.com/apitoken", "Your API key is shown on that page. Scroll down if you do not see it.", Debrid.RdUser, x => s.RdToken = x, "\\b[A-Z0-9]{52}\\b"); break;
                case "tb": Guide("TorBox", "https://torbox.app/settings", "Open Settings, then find API Token and copy it.", Debrid.TbUser, x => s.TbToken = x, "\\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\\b"); break;
                case "ad": Guide("AllDebrid", "https://alldebrid.com/apikeys/", "Make a new API key on that page (name it Mega Hub +) and copy it.", Debrid.AdUser, x => s.AdToken = x); break;
                case "pm": Guide("Premiumize", "https://www.premiumize.me/account", "Your API key is on your account page. Copy it.", Debrid.PmUser, x => s.PmToken = x); break;
                case "pp": v!.AskText("PikPak email, then Done", em => v.AskText("PikPak password, then Done", async pw => { v.Say("Signing in to PikPak..."); var u = await PikPak.Login(s, em.Trim(), pw); Fill(); v.Say(u == null ? "PikPak did not accept the sign-in. It is experimental and may be blocked." : "Connected as " + u + "."); })); break;
                case "dav": v!.AskText("WebDAV address (https://...), then Done", a => v.AskText("Username (or leave empty), then Done", u => v.AskText("Password (or leave empty), then Done", p => { s.DavUrl = a.Trim(); s.DavUser = u; s.DavPass = p; s.Save(); Fill(); v.Say("Saved."); }))); break;
                case "jf": v!.AskText("Jellyfin or Emby address (http://...:8096), then Done", a => v.AskText("Username, then Done", u => v.AskText("Password, then Done", async p => { v.Say("Signing in..."); var tok = await Jellyfin.Login(a.Trim(), u, p); if (tok == null) { v.Say("Could not sign in. Check the address, username and password."); return; } s.JfUrl = a.Trim().TrimEnd('/'); s.JfUser = tok.Value.userId; s.JfToken = tok.Value.token; s.Save(); Fill(); v.Say("Connected."); }))); break;
                case "iptv": v!.AskText("Paste your M3U playlist link, then Done", x => { s.IptvUrl = x.Trim(); s.Save(); Fill(); v.Say("Saved."); }); break;
                case "tmdb": Guide("TMDB", "https://www.themoviedb.org/settings/api", "Sign up free first (Mega Hub + browser works), then on that page copy the API Key (v3 auth).", TmdbCheck, x => s.TmdbKey = x); break;
                case "en":
                    EasyGuide();
                    break;
                default: v!.Say("Coming later."); break;
            }
        }, hints, null, "Disconnect");
        v.Big = true;
        v.OnY = () => { var k = v!.Current?.Tag as string; if (k is "rd" or "tb" or "ad" or "pm") { if (!s.OffServices.Remove(k)) s.OffServices.Add(k); s.Save(); Fill(); } };
        v.SetCustomHints(("A", "Enter", "Connect"), ("Y", "Y", "Switch on/off"), ("X", "X", "Disconnect"), ("B", "Esc", "Back"));
        v.OnX = () =>
        {
            switch (v!.Current?.Tag as string) { case "rd": s.RdToken = null; break; case "tb": s.TbToken = null; break; case "ad": s.AdToken = null; break; case "pp": s.PpToken = null; s.PpRefresh = null; s.PpUser = null; break; case "pm": s.PmToken = null; break; case "dav": s.DavUrl = null; s.DavUser = null; s.DavPass = null; break; case "jf": s.JfUrl = null; s.JfToken = null; s.JfUser = null; break; case "iptv": s.IptvUrl = null; break; case "tmdb": s.TmdbKey = null; break; case "en": s.EasynewsUser = null; s.EasynewsPass = null; break; }
            s.Save(); Fill();
        };
        show(v); Fill();
    }

    // ---- Web links: sites that open full screen like YouTube. A few come ready; you add your own.
    static readonly (string name, string url)[] ReadyLinks = { ("Pluto TV", "https://pluto.tv"), ("Tubi", "https://tubitv.com") };

    static string RootOf(string host) { var p = host.ToLowerInvariant().Split('.'); return p.Length <= 2 ? host.ToLowerInvariant() : string.Join(".", p.Skip(p.Length - 2)); }

    public void WebLinks()
    {
        PickView? v = null;
        void Fill()
        {
            var l = new List<PickItem> { new("+ Add a web link", "Paste a web address", null, "add") };
            foreach (var (n, u) in ReadyLinks) l.Add(new PickItem(n, "Ready made", null, u));
            foreach (var u in s.WebLinks) l.Add(new PickItem(Uri.TryCreate(u, UriKind.Absolute, out var x) ? x.Host.Replace("www.", "") : u, "Yours.  X removes it", null, u));
            v!.SetItems(l);
        }
        void OpenSite(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) { v!.Say("That is not a web address."); return; }
            var scoped = SiteScope.For(url);
            var root = RootOf(u.Host);
            Func<string, bool> allow = scoped?.allows ?? (x => x.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase) || (Uri.TryCreate(x, UriKind.Absolute, out var y) && y.Scheme == "https" && (y.Host.ToLowerInvariant() == root || y.Host.ToLowerInvariant().EndsWith("." + root))));
            if (WebSite != null) WebSite(url, scoped?.label ?? u.Host.Replace("www.", ""), allow); else web(url);
        }
        v = new PickView(s, "Web links  ·  open full screen", "Pick a site. To leave it: Alt+1, or Start on the controller.", false, home, it =>
        {
            if (it.Tag as string == "add")
            {
                v!.AskText("Paste the web address (https://...), then Done", x =>
                {
                    x = x.Trim(); if (!x.Contains("://")) x = "https://" + x;
                    if (!Uri.TryCreate(x, UriKind.Absolute, out var u) || u.Scheme != "https" || !u.Host.Contains('.')) { v.Say("That is not a safe https address."); return; }
                    if (!s.WebLinks.Contains(x)) { s.WebLinks.Add(x); s.Save(); }
                    Fill(); v.Say("Added.");
                });
                return;
            }
            if (it.Tag is string url) OpenSite(url);
        }, hints);
        v.OnX = () => { if (v!.Current?.Tag is string u && s.WebLinks.Remove(u)) { s.Save(); Fill(); } };
        v.SetCustomHints(("A", "Enter", "Open / add"), ("X", "X", "Remove yours"), ("B", "Esc", "Back"));
        show(v); Fill();
    }

    // ---- Official apps: the real apps from the Microsoft Store
    public void OfficialApps()
    {
        PickView? v = null;
        Dictionary<string, string> have = new();
        void Fill()
        {
            v!.SetItems(MegaHubPlus.OfficialApps.List.Select(a =>
            {
                var id = MegaHubPlus.OfficialApps.Find(have, a.name);
                return new PickItem(a.name, id != null ? "Installed.  A opens it" : "Not installed.  A opens its Store page, then press Get", null, a);
            }).ToList());
        }
        v = new PickView(s, "Official apps  ·  you need your own subscription", "The real apps from the Microsoft Store. Mega Hub + only opens them. Controller use depends on each app.", false, home, it =>
        {
            var a = ((string name, string query))it.Tag!;
            var id = MegaHubPlus.OfficialApps.Find(have, a.name);
            if (id != null) { MegaHubPlus.OfficialApps.Launch(id); v!.Say("Opening " + a.name + "... Come back with Alt+Tab."); }
            else { MegaHubPlus.OfficialApps.OpenStore(a.query); v!.Say("Opening the Microsoft Store for " + a.name + "."); }
        }, hints);
        v.SetCustomHints(("A", "Enter", "Open"), ("B", "Esc", "Back"));
        show(v); Fill(); v.Say("Looking for installed apps...");
        _ = Task.Run(async () => { have = await MegaHubPlus.OfficialApps.Installed(); Avalonia.Threading.Dispatcher.UIThread.Post(() => { Fill(); v.Say(""); }); });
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
        if (!string.IsNullOrEmpty(s.AdToken)) return await Debrid.AdResolve(s.AdToken!, st.InfoHash!, st.FileIdx);
        if (!string.IsNullOrEmpty(s.PmToken)) return await Debrid.PmResolve(s.PmToken!, st.InfoHash!, st.FileIdx);
        if (!string.IsNullOrEmpty(s.PpToken)) return await PikPak.Resolve(s, st.InfoHash!);
        return (null, "This one is a torrent. Connect a debrid service (Real-Debrid, TorBox, AllDebrid, Premiumize) in Media > Connections to play it.");
    }
}
