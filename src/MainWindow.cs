using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

public class MainWindow : Window
{
    readonly AppSettings st = AppSettings.Load();
    readonly Gamepad pad;
    readonly HintBar hints;
    readonly Grid root = new();
    // while the pad is in use, a see-through cover hides the pointer (tiles with their own hand cursor included); the real mouse moving removes it
    readonly Border shield = new() { Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.None), IsVisible = false, ZIndex = 999 };
    Point? shieldFrom;
    void HidePointer() { if (PcTools.MouseOn || shield.IsVisible) return; shieldFrom = null; shield.IsVisible = true; }

    public MainWindow()
    {
        Title = "Mega Hub +";
        try { Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://MegaHubPlus/Assets/app/megahubplus.png"))); } catch { }
        Width = 1280;
        Height = 720;
        Background = Brushes.Black;
        KeyDown += OnKeyDown;
        // the pointer hides while you use the controller and comes back as soon as the mouse moves
        AddHandler(PointerMovedEvent, (_, _) => { if (Cursor != null) Cursor = null; }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        DiscordRpc.Start(st);
        TextInput += OnText;
        base.Content = root;
        shield.PointerMoved += (_, e) => { var p = e.GetPosition(this); if (shieldFrom == null) { shieldFrom = p; return; } if (Math.Abs(p.X - shieldFrom.Value.X) + Math.Abs(p.Y - shieldFrom.Value.Y) > 6) shield.IsVisible = false; };
        shield.PointerPressed += (_, _) => shield.IsVisible = false;
        pad = new Gamepad(k => { if (IsActive) { if (!PcTools.MouseOn) { Cursor = new Cursor(StandardCursorType.None); HidePointer(); } Sfx.ForKey(k); hints.Flash(k); if (powerMenu != null) { powerMenu.OnKey(k); return; } if (updPrompt != null) { updPrompt.OnKey(k); return; } if (GameRowStyle.HeaderKey(k, Content)) return; if (k == Key.S && (Content is ConsoleRowLook || Content is GameRowLook || Content is LibraryLook || Content is PosterLook)) { ShowOptions(); return; } if (Content is IKeyHandler h) h.OnKey(k); } }, () => Environment.Exit(0));
        hints = new HintBar(() => pad.Connected, () => pad.Kind, k => { hints!.Flash(k); if (Content is IKeyHandler h) h.OnKey(k); }, () => PadIcons.Resolve(st.PadIcons, pad.Connected, pad.Preset));
        Opened += (_, _) =>
        {
            if (st.ShellMode) ApplyMode();
            // stayed up for 8 seconds = a good start
            var ok = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            ok.Tick += (_, _) => { ok.Stop(); Startup.MarkOk(); };
            ok.Start();
            if (!Startup.Smoke)
            {
                var chk = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
                chk.Tick += async (_, _) => { chk.Stop(); var info = await Updater.CheckAsync(st); if (info != null) ShowUpdatePrompt(info); };
                chk.Start();
            }
            if (Startup.Smoke)
            {
                var done = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                done.Tick += (_, _) => { AppLog.Write("smoke test ok"); Environment.Exit(0); };
                done.Start();
            }
        };
        GameLibrary.Configure(st); Igdb.Init(st); _ = Weather.RefreshAsync(st); Sgdb.Init(st); _ = Sgdb.PrefetchAsync(GameLibrary.Games);
        _ = Igdb.PrefetchAsync(GameLibrary.Games);
        PhoneLink.Start(); RemotePlay.OpenWeb = u => Content = new BrowserView(st, u, ShowSettings, hints);
        RemotePlay.OnPrompt = () => { if (RemotePlay.AskNow && Content is not SettingsView) ShowSettings(); }; RemotePlay.CheckForUpdate(); GameRowStyle.SoftEdges = st.SoftEdges; Backdrops.Current = st.Background; Backdrops.Fps = st.BgFps; Backdrops.EnsureFolder();
        GameRowStyle.ThemeIndex = st.Theme; Sfx.On = !st.SoundsOff; if (!Startup.Smoke) Sfx.MusicStart(st.MusicOn);
        LookBase.PadOn = () => pad.Connected;
        Hatch.Kill = st.KillKeys;
        Hatch.Start(ToggleDesktop);
        Hatch.PadHome = ShowControlCenter;
        GameRowStyle.OpenTabs = ShowTabsScreen; GameRowStyle.GoHome = ShowFrontPage; GameRowStyle.AppFull = () => st.FillScreen; GameRowStyle.ToggleAppMode = () => { st.FillScreen = !st.FillScreen; st.Save(); ApplyMode(); chip.Flash(st.FillScreen ? "App desktop mode: full screen" : "App window mode: a normal window", 2500); };
        News.OpenSetup = () => Content = new NewsView(st, ShowTabsScreen, hints, true);
        Overlay.Freeze = st.OverlayFreeze;
        void BringFront() { WindowState = WindowState.FullScreen; Topmost = true; Activate(); var tt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; tt.Tick += (_, _) => { tt.Stop(); Topmost = false; }; tt.Start(); }
        Overlay.GoHome = () => { BringFront(); ShowFrontPage(); };
        Overlay.OpenSettings = () => { BringFront(); ShowSettings(); };
        Overlay.OpenWifi = () => { BringFront(); ShowWifi(); };
        Overlay.OpenPower = () => { BringFront(); ShowPower(); };
        GameRowStyle.OpenWifi = ShowWifi;
        GameRowStyle.OpenPower = ShowPower;
        // when a game that Mega Hub + started closes, come back to the front on the home screen
        {
            Game? watched = null; bool seen = false, busy = false; int missing = 0;
            var gw = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            gw.Tick += async (_, _) =>
            {
                var g = GameLibrary.Running;
                if (g != watched) { watched = g; seen = false; missing = 0; }
                if (g == null || busy || Overlay.IsOpen) return;
                busy = true;
                try
                {
                    bool run = await Task.Run(() => GameLibrary.IsRunning(g));
                    if (g != GameLibrary.Running) return;
                    if (run) { seen = true; missing = 0; return; }
                    if (!seen || ++missing < 2) return;
                    GameLibrary.Running = null; watched = null;
                    if (!IsActive) { BringFront(); ShowLook(); }
                }
                catch { }
                finally { busy = false; }
            };
            gw.Start();
        }
        PcTools.Say = m => chip.Flash(m, 4000); PcTools.Start(); PadKeyboard.Hook();
        PcTools.Cfg = st; ModManager.Open = g => { Content = new ModsView(st, g, () => ShowGame(g), hints); }; PcTools.OpenTutorial = () => { Content = new ControlsTutorial(st, ShowSettings, hints); }; PcTools.OpenMapPage = () => { Content = new PadMapView(st, ShowSettings, hints); };
        Notices.OpenPage = () => { Content = new NoticesView(st, ShowLook, hints); };
        couch = ShellControl.StartedAsShell && !Startup.Smoke;
        if (couch && !string.IsNullOrEmpty(st.MainScreen)) { try { MainScreen.MakeMain(st, st.MainScreen); } catch { } }   // Couch mode: the chosen screen (like the TV) becomes the Windows main screen
        ApplyMode();
        ScreenPlan.Main = this; ScreenPlan.St = st; RemotePlay.Chosen = st.SunshinePath;
        ScreenPlan.ShowKeep = (k, u) => { keepPrev = Content; Content = new ScreenKeepView(hints, k, u); };
        ScreenPlan.HideKeep = () => { if (Content is ScreenKeepView) { Content = keepPrev; hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back")); } };
        DispatcherTimer.RunOnce(() => ScreenPlan.Reapply(st), TimeSpan.FromMilliseconds(900));
        var keepFocus = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        keepFocus.Tick += (_, _) =>
        {
            if (!st.KeepFocus || !IsVisible || WindowState == WindowState.Minimized || IsActive || !FocusKeeper.FocusLostToNothing()) return;
            Topmost = true; Activate();
            DispatcherTimer.RunOnce(() => Topmost = st.ShellMode, TimeSpan.FromMilliseconds(300));
        };
        keepFocus.Start();
        KeyLock.Enabled = st.LockKeys; Overlay.MinimizeExclusive = st.OverlayMinimize;
        if (couch) KeyLock.Start(() => couch && IsActive);   // Couch mode only: the Windows key and other ways out are blocked
        if (Startup.SafeMode) ShowSafe();
        else if (couch) ShowChooser();
        else NormalStart();
    }

    bool couch;
    object? keepPrev;

    void NormalStart()
    {
        if (Profiles.Names.Count > 1 && !Profiles.Chosen && !Startup.Smoke) ShowProfilePicker();
        else if (!st.SetupDone) ShowSetup();
        else if (st.AskModeAtStart && !Startup.Smoke) ShowTabsScreen();   // "where to?" screen at every start
        else ShowLook();
    }

    // right after Windows sign-in, when Mega Hub + is the shell
    void ShowChooser()
    {
        Content = new StartChooser(st, NormalStart, PcMode, ShowSettings, hints);
    }

    // PC mode: bring the normal desktop up and close Mega Hub + completely
    void PcMode()
    {
        couch = false; KeyLock.Stop();
        try { MainScreen.Restore(st); } catch { }   // PC mode: screens back as they were
        ShellControl.SkipRestore = true;
        ShellControl.StartExplorer();
        if (st.PcController) { PcHelper(); return; }
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += (_, _) => Environment.Exit(0);
        t.Start();
    }

    // PC mode with the Controller switch on: no window and no pictures stay loaded. Only the small pad mouse and keyboard watcher runs.
    // Clicking both sticks turns the mouse off, and then Mega Hub + closes completely (no memory used).
    void PcHelper()
    {
        Content = null; ShowInTaskbar = false; Topmost = false; Hide();
        if (!PcTools.MouseOn) PcTools.ToggleMouse();
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        t.Tick += (_, _) => { if (!PcTools.MouseOn && !PadKeyboard.Active) Environment.Exit(0); };
        t.Start();
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    }

    // opened from a running game with View + Menu held on the pad
    void ShowControlCenter()
    {
        // only from other programs and games; inside Mega Hub + itself the normal screens and buttons are used
        if (IsActive) return;
        var g = GameLibrary.Running;
        if (g != null && !GameLibrary.IsRunning(g)) g = null;
        if (g != null) DiscordTools.RememberGame(g);
        WindowState = WindowState.FullScreen; Topmost = true; Activate();
        void Leave() { if (g != null) { Topmost = false; WindowState = WindowState.Minimized; } else ShowLook(); }
        ControlCenter? cc = null;
        var acts = new CcActions
        {
            Close = Leave, Resume = Leave,
            QuitGame = () => { _ = Task.Run(async () => { await GameLibrary.Quit(g!, m => Dispatcher.UIThread.Post(() => cc!.Say(m))); GameLibrary.Running = null; Dispatcher.UIThread.Post(ShowLook); }); },
            SwitchGame = () => PickNext(g!),
            Home = () => ShowLook(), Media = () => ShowMedia(), News = () => { if (!OpenExtraTab(4)) ShowLook(); },
            Settings = ShowSettings,
            Discord = () => { if (DiscordTools.Open() && g != null) { Topmost = false; WindowState = WindowState.Minimized; } else if (!DiscordTools.Installed) { cc!.Say("Discord is not installed on this PC."); } },
            BackToGame = () => { Topmost = false; WindowState = WindowState.Minimized; Task.Run(async () => { await Task.Delay(400); DiscordTools.BackToGame(); }); },
        };
        cc = new ControlCenter(st, g, acts, hints);
        Content = cc;
    }

    void ShowGameHome()
    {
        var g = GameLibrary.Running;
        if (g == null || !GameLibrary.IsRunning(g)) return;
        WindowState = WindowState.FullScreen; Topmost = true; Activate();
        PickView? v = null;
        DiscordTools.RememberGame(g);
        void Resume() { Topmost = false; WindowState = WindowState.Minimized; }
        v = new PickView(st, g.Title, "Playing now", false, Resume, it =>
        {
            switch (it.Tag as string)
            {
                case "resume": Resume(); break;
                case "quit": _ = Task.Run(async () => { await GameLibrary.Quit(g, m => v!.Say(m)); GameLibrary.Running = null; Dispatcher.UIThread.Post(ShowLook); }); break;
                case "switch": PickNext(g); break;
                case "home": ShowLook(); break;
                case "discord": if (DiscordTools.Open()) { Topmost = false; WindowState = WindowState.Minimized; } else v!.Say("Discord is not installed on this PC."); break;
                case "back": Topmost = false; WindowState = WindowState.Minimized; Task.Run(async () => { await Task.Delay(400); DiscordTools.BackToGame(); }); break;
                case "mute": DiscordTools.ToggleMute(); v!.Say("Sent your Mute shortcut (Ctrl+Shift+M). Set it in Discord > Keybinds."); break;
                case "deafen": DiscordTools.ToggleDeafen(); v!.Say("Sent your Deafen shortcut (Ctrl+Shift+D). Set it in Discord > Keybinds."); break;
            }
        }, hints);
        Content = v;
        v.SetItems(new List<PickItem> { new("Resume " + g.Title, "", null, "resume"), new("Quit game", "Closes it and saves", null, "quit"), new("Quit and switch to...", "Closes it, then opens another game", null, "switch"), new("Open Discord", "Chat and voice, then come back", null, "discord"), new("Back to game", "After Discord", null, "back"), new("Mute / unmute Discord", "Needs the shortcut set in Discord", null, "mute"), new("Deafen / undeafen Discord", "Needs the shortcut set in Discord", null, "deafen"), new("Mega Hub + home", "Leave the game running", null, "home") }, "");
    }

    void PickNext(Game current)
    {
        PickView? v = null;
        v = new PickView(st, "Switch to", "Pick the next game. " + current.Title + " will be closed first.", true, ShowGameHome, it =>
        {
            var next = (Game)it.Tag!;
            _ = Task.Run(async () =>
            {
                if (!await GameLibrary.Quit(current, m => v!.Say(m))) return;
                v!.Say("Starting " + next.Title + "...");
                GameLibrary.Launch(next);
                await Task.Delay(1500);
                Dispatcher.UIThread.Post(() => { Topmost = false; WindowState = WindowState.Minimized; });
            });
        }, hints);
        Content = v;
        v.SetItems(GameLibrary.Games.Where(x => x.Title != current.Title).Select(x => new PickItem(x.Title, x.Source ?? "Steam", x.CoverPath, x)).ToList(), "No other games found.");
    }

    // who is playing? only shown when there is more than one profile
    void ShowProfilePicker()
    {
        PickView? v = null;
        v = new PickView(st, "Who is playing?", "Pick a profile.", false, () => { }, it => { var n = (string)it.Tag!; if (n == Profiles.Active) { if (!st.SetupDone) ShowSetup(); else ShowLook(); } else Profiles.SwitchTo(n); }, hints);
        Content = v;
        v.SetItems(Profiles.Names.Select(n => new PickItem(n, n == Profiles.Active ? "Last used" : "", null, n)).ToList(), "");
    }

    // Windows desktop <-> Mega Hub +. Leaves the app running in the background.
    bool onDesktop;
    void ToggleDesktop()
    {
        onDesktop = !onDesktop;
        if (onDesktop) { Topmost = false; WindowState = WindowState.Minimized; }
        else { WindowState = (st.ShellMode || st.FillScreen) ? WindowState.FullScreen : WindowState.Normal; Topmost = st.ShellMode; Activate(); }
    }

    PowerMenu? powerMenu;
    void ShowPower()
    {
        if (powerMenu != null) return;
        powerMenu = new PowerMenu(() => { if (powerMenu != null) { root.Children.Remove(powerMenu); powerMenu = null; } });
        root.Children.Add(powerMenu);
    }

    UpdatePrompt? updPrompt;
    void ShowUpdatePrompt(Updater.Info info)
    {
        if (updPrompt != null) return;
        void Close() { if (updPrompt != null) { root.Children.Remove(updPrompt); updPrompt = null; } }
        updPrompt = new UpdatePrompt(info,
            () => System.Threading.Tasks.Task.Run(async () =>
            {
                try { await Updater.InstallAsync(m => Dispatcher.UIThread.Post(() => updPrompt?.Say(m))); }
                catch (Exception ex) { Dispatcher.UIThread.Post(() => updPrompt?.Fail("Update failed: " + ex.Message + " (nothing was changed)")); }
            }),
            () => { st.SkippedUpdate = info.Version; st.Save(); Close(); });
        root.Children.Add(updPrompt);
    }

    // current screen sits under the hint bar
    new object? Content
    {
        get => root.Children.Count > 0 ? root.Children[0] : null;
        set
        {
            root.Children.Clear();
            if (value is Control c) { root.Children.Add(c); root.Children.Add(hints); root.Children.Add(chip); root.Children.Add(shield); }
            if (updPrompt != null) root.Children.Add(updPrompt);
            if (powerMenu != null) root.Children.Add(powerMenu);
        }
    }

    void ShowSafe()
    {
        Content = new SafeView(
            () => { Startup.SafeMode = false; Startup.MarkOk(); ShowLook(); },
            () =>
            {
                ShellControl.Disable();
                if (!ShellControl.ExplorerRunning()) ShellControl.StartExplorer();
                st.ShellMode = false; st.Save(); ApplyMode();
                Startup.SafeMode = false; Startup.MarkOk();
                ShowLook();
            },
            () =>
            {
                st.ShellMode = false; st.Shape = TileShape.Short; st.Save(); ApplyMode();
                ShellControl.Disable();
                Startup.SafeMode = false; Startup.MarkOk();
                ShowLook();
            },
            () => Environment.Exit(0));
        hints.Set(("A", "Enter", "Select"), ("▲▼", "↑↓", "Move"));
    }

    void ShowLook()
    {
        if (st.Layout == HomeLayout.GameRow)
        {
            var row = new GameRowLook(st);
            row.ShowTabs = ShowTabsScreen;
            row.OpenSettings = ShowSettings;
            row.OpenApps = ShowApps;
            row.OpenGame = ShowGame;
            Content = row;
            hints.Set(("A", "Enter", "Open"), ("Y", "Y", "Favorite"), ("X", "X", "Sort"));
            return;
        }
        if (st.Layout == HomeLayout.Library || st.Layout == HomeLayout.Poster)
        {
            void Browse(bool searching)
            {
                if (searching) hints.Set(("A", "Enter", "Press key"), ("B", "Esc", "Close search"));
                else if (st.Layout == HomeLayout.Library) hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back"), ("X", "X", "Filter"), ("Y", "Y", "Search"), ("≡", "S", "Menu"));
                else hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back"), ("X", "X", "Filter"), ("Y", "Y", "Search"), ("≡", "S", "Menu"));
            }
            if (st.Layout == HomeLayout.Library)
            {
                var lib = new LibraryLook(st) { OpenSettings = ShowSettings, OpenApps = ShowApps, ShowTabs = ShowTabsScreen, OpenGame = ShowGame, OpenHome = () => ShowHome(), Hints = Browse };
                Content = lib;
            }
            else
            {
                var po = new PosterLook(st) { OpenSettings = ShowSettings, OpenApps = ShowApps, ShowTabs = ShowTabsScreen, OpenGame = ShowGame, OpenHome = () => ShowHome(), Hints = Browse };
                Content = po;
            }
            Browse(false);
            return;
        }
        LookBase look = new ConsoleRowLook(st);
        look.OpenSettings = ShowSettings;
        look.OpenApps = ShowApps;
        if (look is ConsoleRowLook c0) { c0.OpenGame = ShowGame; c0.OpenTabs = cur => { Content = new TabsView(st, cur, ShowLook, i => { if (OpenExtraTab(i)) return; ConsoleRowLook.LastTab = i; ShowLook(); }, hints, ShowApps, ShowMyHome); }; }
        Content = look;
        void BrowseHints() => hints.Set(("A", "Enter", "Open"), ("Y", "Y", "Favorite"), ("X", "X", "Sort"));
        BrowseHints();
        if (look is ConsoleRowLook crl)
            crl.MenuChanged = open => { if (open) hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Close")); else BrowseHints(); };
    }

    // the Tabs screen for the layouts without a tab row: Games goes home, News opens the headlines
    void ShowTabsScreen()
    {
        Content = new TabsView(st, 0, ShowLook, i => { if (!OpenExtraTab(i)) ShowLook(); }, hints, ShowApps, ShowMyHome);
    }

    // play a link or file: the built-in video player if it is installed, else the web engine
    void PlayMedia(string src, string name, Action? backTo = null)
    {
        backTo ??= ShowMedia;
        if (!src.StartsWith("file:") || true)
        {
            st.MediaRecent.RemoveAll(r => r.Url == src);
            st.MediaRecent.Insert(0, new MediaLink { Name = name, Url = src });
            if (st.MediaRecent.Count > 8) st.MediaRecent.RemoveRange(8, st.MediaRecent.Count - 8);
            st.Save();
        }
        if (Mpv.Available) Content = new PlayerView(st, src.StartsWith("file:") ? new Uri(src).LocalPath : src, name, backTo, hints);
        else Content = new BrowserView(st, src, backTo, hints);
    }

    // tabs that open their own screen; false means "go to the normal Games screen"
    bool OpenExtraTab(int i)
    {
        switch (i)
        {
            case 1: ShowMedia(); return true;
            case 2: Content = StoresScreen.Create(st, ShowTabsScreen, c => Content = c, hints); return true;
            case 3: Content = FriendsScreen.Create(st, ShowTabsScreen, c => Content = c, hints, u => Content = new BrowserView(st, u, ShowTabsScreen, hints)); return true;
            case 4: Content = new NewsView(st, ShowTabsScreen, hints); return true;
            case 5: Content = new BrowserView(st, "https://www.youtube.com", ShowTabsScreen, hints, "YouTube", YtScope.Allows, ShowLook); return true;   // the official site only, whole window
            case 6: Content = new MusicView(st, ShowTabsScreen, u => Content = new BrowserView(st, u, ShowMusic, hints), hints); return true;
            case 7: Content = new BrowserView(st, "https://www.google.com", ShowTabsScreen, hints); return true;
            case 8: ShowRemote(); return true;
            case 11: Content = new VrView(st, ShowTabsScreen, LaunchEmulator, hints); return true;
            case 12: Content = new BrowserView(st, "https://www.exophase.com/", ShowTabsScreen, hints, "Achievements"); return true;   // Exophase's own site inside the app; nothing of theirs is copied
            case 10: Content = new FilesView(st, ShowTabsScreen, hints); return true;
            case 9: Content = new EmulatorsView(st, ShowTabsScreen, LaunchEmulator, hints); return true;
        }
        return false;
    }

    void ShowRemote()
    {
        RemotePlay.OpenWeb = u => Content = new BrowserView(st, u, ShowRemote, hints);
        Content = RemoteView.Create(st, ShowTabsScreen, u => Content = new BrowserView(st, u, ShowRemote, hints), () => { Content = new SettingsView(st, ShowRemote, ApplyMode, ShowSetup, 6); hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back")); }, hints);
    }

    void ShowYouTube() { OpenExtraTab(5); }
    void ShowMusic() { OpenExtraTab(6); }

    MediaFlow NewFlow()
    {
        var f = new MediaFlow(st, hints, c => Content = c, ShowMedia, (u, n) => PlayMedia(u, n), u => Content = new BrowserView(st, u, ShowMedia, hints), (u, back) => Content = new BrowserView(st, u, back, hints));
        f.WebSite = (u, label, allows) => Content = new BrowserView(st, u, ShowMedia, hints, label, allows, ShowMedia);
        f.WebScan = (u, back, found) => { var bv = new BrowserView(st, u, back, hints); bv.OnText = found; Content = bv; };
        return f;
    }

    void RunMediaKey(MediaFlow f, string k)
    {
        if (k.StartsWith("play:")) { var u = k.Substring(5); var r = st.MediaRecent.FirstOrDefault(x => x.Url == u); PlayMedia(u, r?.Name ?? "Now playing"); }
        else if (k.StartsWith("search:")) f.SearchTitles(k.Substring(7));
        else if (k == "private") OpenPrivateBrowser();
        else if (k == "weblinks") f.WebLinks(); else if (k == "official") f.OfficialApps(); else if (k == "addons") f.AddonList(); else if (k == "tracker") f.Tracker(); else if (k == "iptv") f.LiveTv(); else if (k == "jellyfin") f.JellyfinHome(); else if (k == "dav") f.DavBrowse(); else if (k == "trakt") f.TraktHome(); else if (k == "connections") f.Connections(); else if (k == "easynews") f.EasynewsSearch(); else f.Browse(k);
    }

    // Private browser in the Media list: opens at once, or after the screen-lock combo when the lock is on
    void OpenPrivateBrowser()
    {
        void Open() { Content = new BrowserView(st, "https://duckduckgo.com", ShowMedia, hints, "Private browser"); }
        if (ScreenLock.Enabled(st) && !ScreenLock.IsOpen) Content = new LockView(st, hints, false, ok => { if (ok) Open(); else ShowMedia(); });
        else Open();
    }

    // Media home: your apps as tiles (Debrify, Stremio and up to four more).
    void ShowMedia()
    {
        var f = NewFlow();
        Content = new MediaHome(st, ShowTabsScreen, k => RunMediaKey(f, k), ShowYouTube, hints, LaunchShelf, ShowShelfPicker);
    }

    // starts an emulator and comes back when it is closed (the Guide button also brings this app back)
    void LaunchEmulator(string path)
    {
        Topmost = false; WindowState = WindowState.Minimized;
        void ComeBack() { WindowState = st.ShellMode ? WindowState.FullScreen : WindowState.Normal; Topmost = true; Activate(); DispatcherTimer.RunOnce(() => Topmost = st.ShellMode, TimeSpan.FromMilliseconds(500)); }
        _ = Task.Run(async () =>
        {
            try
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(path) ?? "" });
                if (p != null) await p.WaitForExitAsync();
            }
            catch (Exception ex) { AppLog.Write("emulator start: " + ex.Message); }
            Dispatcher.UIThread.Post(ComeBack);
        });
    }

    // starts an app from Media home, fills the screen with it and comes back when it is closed (Guide also brings this app back)
    void LaunchShelf(string path)
    {
        Topmost = false; WindowState = WindowState.Minimized;
        void ComeBack(bool keepTop)
        {
            WindowState = st.ShellMode ? WindowState.FullScreen : WindowState.Normal; Topmost = true; Activate();
            DispatcherTimer.RunOnce(() => Topmost = st.ShellMode, TimeSpan.FromMilliseconds(keepTop ? 700 : 300));
        }
        _ = Task.Run(async () =>
        {
            var (started, proc) = await AppShelf.StartAndFit(path);
            if (!started) { Dispatcher.UIThread.Post(() => ComeBack(false)); return; }
            if (proc == null) return;
            try { if (st.ShellMode) await AppShelf.Hold(proc); else await proc.WaitForExitAsync(); } catch { }
            Dispatcher.UIThread.Post(() => ComeBack(true));
        });
    }

    // "Add an app": Debrify and Stremio (if taken off) first, then everything in your Start menu
    void ShowShelfPicker()
    {
        PickView? v = null;
        v = new PickView(st, "Add an app", "Pick a program to put on Media home.", false, ShowMedia, it =>
        {
            var e = (ShelfEntry)it.Tag!;
            if (st.Shelf.Count < AppShelf.Max && !st.Shelf.Any(x => x.Id == e.Id && x.Path == e.Path)) { st.Shelf.Add(e); st.Save(); }
            ShowMedia();
        }, hints);
        Content = v;
        _ = Task.Run(() =>
        {
            var items = new List<PickItem>();
            foreach (var b in AppShelf.BuiltIns.Where(b => !st.Shelf.Any(x => x.Id == b.Id))) items.Add(new PickItem(b.Name + " (official)", "Downloaded and updated from here", null, b));
            foreach (var a in AppLibrary.Load().Where(a => !a.Target.StartsWith("megahub:") && !string.IsNullOrEmpty(a.Target))) items.Add(new PickItem(a.Name, a.Note, null, new ShelfEntry { Id = "custom", Name = a.Name, Path = a.Target }));
            Dispatcher.UIThread.Post(() => v!.SetItems(items, "No apps found."));
        });
    }

    // the logo: always the very first page (first tab, first item), never the last tab you were on
    void ShowFrontPage() { ConsoleRowLook.LastTab = 0; ConsoleRowLook.LastSel = 0; ShowLook(); }

    void ShowOptions()
    {
        var prev = Content;
        Content = new OptionsPanel(st, hints, () => { Content = prev; hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back")); }, ShowSettings, ShowWifi);
    }

    void ShowWifi() { Content = new WifiView(st, ShowLook, hints); }
    void ShowMyHome() { Content = new AppsView(st, ShowTabsScreen, hints, ShowBrowser, true, ShowAppPicker); }
    void ShowAppPicker() { Content = new AppsView(st, ShowMyHome, hints, ShowBrowser); }
    void ShowApps() { Content = new AppsView(st, ShowLook, hints, ShowBrowser); }

    void ShowBrowser(string url)
    {
        if (url.StartsWith("stream:")) { Content = new StreamView(st, ShowApps, hints); return; }
        var sc = SiteScope.For(url);
        if (sc.HasValue) Content = new BrowserView(st, url, ShowApps, hints, sc.Value.label, sc.Value.allows, ShowLook);   // locked to its own site, whole window
        else Content = new BrowserView(st, url, ShowApps, hints);
    }

    // Home from the Library / Poster layouts: the Game Row, without changing your saved choice
    void ShowHome()
    {
        var row = new GameRowLook(st) { OpenSettings = ShowSettings, OpenApps = ShowApps, ShowTabs = ShowTabsScreen, OpenGame = ShowGame };
        Content = row;
        hints.Set(("A", "Enter", "Open"), ("Y", "Y", "Favorite"), ("X", "X", "Sort"), ("B", "Esc", "Back"));
    }

    void ShowGame(Game g)
    {
        if (st.Layout != HomeLayout.Dashboard) Content = new GameRowPage(g, st, ShowLook, hints);
        else Content = new GameView(g, ShowLook, hints);
    }

    void ShowSetup()
    {
        Content = new SetupView(st, ApplyMode, AfterSetup, hints, () => { Content = new SettingsView(st, ShowLook, ApplyMode, ShowSetup, 3); hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back")); });
    }

    // after setup: the controls practice once, then the games
    void AfterSetup()
    {
        if (st.TutorialSeen) { ShowLook(); return; }
        st.TutorialSeen = true; st.Save();
        Content = new ControlsTutorial(st, ShowLook, hints);
    }

    void ShowPadTest()
    {
        Content = new PadTestView(() => { ShowSettings(); }, () => PadIcons.Resolve(st.PadIcons, pad.Connected, pad.Preset));
        hints.Set(("B", "Esc", "Back"));
    }

    void ShowSettings()
    {
        if (ScreenLock.SettingsBlocked(st)) { Content = new LockView(st, hints, false, ok => { if (ok) ShowSettings(); else ShowLook(); }); return; }   // lock covers all of Settings
        Content = new SettingsView(st, ShowLook, ApplyMode, ShowSetup, RemotePlay.AskNow ? 6 : 0, ShowPadTest, () => { Content = new CodesView(st, ShowSettings, hints); }, ToggleDesktop, () => { Content = new CreditsView(st, ShowSettings, hints); }, () => { Content = new BuildsView(st, ShowSettings, hints); });
        if (Content is SettingsView sv0) sv0.OpenLock = make => { var back = Content; Content = new LockView(st, hints, make, _ => { Content = back; if (back is SettingsView sv1) sv1.Rebuild(); hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back")); }); };
        hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back"));
    }

    // App mode = normal window. Shell mode = full screen, always on top (no Windows changes).
    void ApplyMode()
    {
        Topmost = st.ShellMode;
        if (!st.ShellMode) { if (st.FillScreen) { SystemDecorations = SystemDecorations.None; WindowState = WindowState.FullScreen; } else { WindowState = WindowState.Normal; SystemDecorations = SystemDecorations.Full; } return; }
        // shell mode goes on the screen that is NOT the main one (if there is one), so the desktop stays usable
        // real shell (no Explorer running) = main screen; preview before sign-out = the other screen
        var target = ShellControl.ExplorerRunning() ? (Screens.All.FirstOrDefault(sc => !sc.IsPrimary) ?? Screens.Primary) : Screens.Primary;
        if (target == null) { WindowState = WindowState.FullScreen; return; }
        // size the window to exactly that screen ourselves (true pixels / that screen's scaling),
        // so it can't spill past the edges on a screen with different scaling than the main one
        void Fit()
        {
            WindowState = WindowState.Normal;
            SystemDecorations = SystemDecorations.None;
            var k = target.Scaling > 0 ? target.Scaling : 1.0;
            Position = target.Bounds.Position;
            Width = target.Bounds.Width / k;
            Height = target.Bounds.Height / k;
        }
        Fit();
        // fix it again once the window has settled on that screen
        DispatcherTimer.RunOnce(Fit, TimeSpan.FromMilliseconds(400));
        DispatcherTimer.RunOnce(Fit, TimeSpan.FromMilliseconds(1500));
    }

    void Screenshot()
    {
        try
        {
            var dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Mega Hub +");
            Directory.CreateDirectory(dir);
            var px = new Avalonia.PixelSize((int)Bounds.Width, (int)Bounds.Height);
            if (px.Width < 10 || px.Height < 10) return;
            using var bmp = new Avalonia.Media.Imaging.RenderTargetBitmap(px, new Avalonia.Vector(96, 96));
            bmp.Render(root);
            var file = System.IO.Path.Combine(dir, "Screenshot " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
            bmp.Save(file);
            chip.Flash("Screenshot saved in Pictures › Mega Hub +");
        }
        catch (Exception ex) { AppLog.Write("screenshot: " + ex.Message); chip.Flash("Could not take the screenshot"); }
    }

    // ---- shortcut words: type # then a word, Enter runs it
    readonly CodeChip chip = new();
    void SaveLog()
    {
        try { var p = AppLog.SaveReport(st); chip.Flash("Log saved to your Desktop: MegaHubPlus-log.txt. Send it to Claude.", 6000); }
        catch (Exception ex) { chip.Flash("Could not save the log: " + ex.Message); }
    }
    string? codeBuf;

    void OnText(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || FocusManager?.GetFocusedElement() is TextBox) return;
        if (codeBuf == null) { if (e.Text == "#") { codeBuf = "#"; chip.Show(codeBuf); } return; }
        if (e.Text.Length == 1 && !char.IsControl(e.Text[0])) { codeBuf += e.Text; chip.Show(codeBuf); }
    }

    void RunCode(string word)
    {
        bool ok = Codes.Run(word, st, a =>
        {
            switch (a)
            {
                case "home": ShowLook(); break;
                case "apps": ShowApps(); break;
                case "settings": case "update": ShowSettings(); break;
                case "codes": Content = new CodesView(st, ShowLook, hints); break;
                case "shell": st.ShellMode = !st.ShellMode; st.Save(); ApplyMode(); break;
                case "shot": Screenshot(); break;
                case "credits": Content = new CreditsView(st, ShowLook, hints); break;
                case "web": ShowBrowser("https://www.google.com"); break;
                case "mouse": PcTools.ToggleMouse(); break;
                case "kill": Environment.Exit(0); break;
            }
        }, m => chip.Flash(m));
        if (!ok) chip.Flash("No shortcut word '" + word.TrimStart('#') + "'. Type #codes to see them.");
    }

    void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (codeBuf != null)
        {
            if (e.Key == Key.Enter) { var w = codeBuf; codeBuf = null; chip.Hide(); RunCode(w); }
            else if (e.Key == Key.Escape) { codeBuf = null; chip.Hide(); }
            else if (e.Key == Key.Back) { codeBuf = codeBuf.Length > 1 ? codeBuf.Substring(0, codeBuf.Length - 1) : null; if (codeBuf == null) chip.Hide(); else chip.Show(codeBuf); }
            e.Handled = true;
            return;
        }
        Sfx.ForKey(e.Key);
        hints.Flash(e.Key);
        if (e.Key == Key.Q && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Alt))
            Environment.Exit(0); // emergency exit, always works
        else if (e.Key == Key.F12 && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Alt)) ToggleDesktop();
        else if (e.Key == Key.F10) Screenshot();
        else if (e.Key == Key.F8) SaveLog();
        else if (e.Key == Key.F7) { if (Content is NoticesView) { } else Notices.OpenPage?.Invoke(); e.Handled = true; }   // pad View button / F7 = Notifications
        else if (e.Key == Key.F11)
            WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
        else if (powerMenu != null) { powerMenu.OnKey(e.Key); e.Handled = true; }
        else if (updPrompt != null) { updPrompt.OnKey(e.Key); e.Handled = true; }
        else if (GameRowStyle.HeaderKey(e.Key, Content)) e.Handled = true;
        else if (Content is IKeyHandler h)
            h.OnKey(e.Key);
    }
}
