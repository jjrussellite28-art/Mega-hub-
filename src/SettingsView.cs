using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Settings: categories on the left, the rows for the chosen category on the right.
public class SettingsView : Grid, IKeyHandler, ITopAware
{
    record Row(string Label, string Value, Action? Act);

    // a short plain-English line shown under a row, so nobody has to guess what it does
    static readonly Dictionary<string, string> Help = new()
    {
        ["Mode now"] = "Couch mode: Mega Hub + fills the whole screen and is built for the controller, like on a TV. PC mode: a normal window you use with the mouse and keyboard. Pick the one you want right now.",
        ["Couch mode shows on"] = "Which screen Couch mode uses, normally your TV. Automatic lets Windows decide.",
        ["PC mode shows on"] = "Which screen PC mode uses, normally your laptop or monitor. Automatic lets Windows decide.",
        ["Identify screens"] = "Shows a big number on every screen for 3 seconds, so you can tell which screen is which in the lists above.",
        ["Bring Mega Hub + to screen"] = "Moves Mega Hub + to the screen you pick, right now. Use it if the app opened on the wrong screen.",
        ["Main screen (Couch mode)"] = "Windows has one main screen, where the taskbar and new windows appear. Couch mode can make your TV the main one. PC mode puts it back the way it was.",
        ["Second screen helper"] = "Puts a big clock and the weather on your second screen, so it is not left empty. Only shows if you have a second screen.",
        ["Screen lock"] = "Stops other people (like kids) from changing your screens and modes. You make a button combo and a keyword, and they unlock it for a set time.",
        ["Change combo"] = "Make a new button combo and keyword for the screen lock.",
        ["Stays unlocked for"] = "How long Settings stays open after you unlock it. Then it locks itself again.",
        ["The lock covers"] = "Screens and modes only locks just this page. All of Settings (kids mode) locks every page.",
        ["Turn the lock off"] = "Deletes the combo and keyword. Anyone can change the screens again.",
        ["Controller mouse"] = "Turns your controller into a mouse for Windows and other apps. Click both sticks to turn it on or off.",
        ["Pad buttons"] = "Choose what B, X, Y, Menu and View do while the controller is a mouse (for example Back, Close, Switch window).",
        ["Controls practice"] = "A short practice run: press each button and watch it turn green. Hold B for 1 second to leave.",
        ["Get newest and restart"] = "Developer only. Gets the newest changes from GitHub, rebuilds the app on this laptop and reopens it. Takes about a minute. Needs the quick-build folder on this laptop.",
        ["Restart app"] = "Developer only. Closes Mega Hub + and opens it again, the same version. Use it to reset the app without touching any file.",
        ["Send feedback"] = "Opens our community page in your browser. Tell us what works, what does not and what you want next.",
        ["About this beta"] = "A short note: this app is early and unfinished, free to use, and we want your opinion.",
        ["App desktop mode / App window mode"] = "Mega Hub + covers the whole screen with no title bar or taskbar. Windows keeps running behind it, and the Windows key still works.",
    };
    public Action<bool>? OpenLock;   // set by MainWindow: opens the lock screen (true = make a new combo)
    public void Rebuild() => Build();

    static readonly (string name, string icon)[] CatsAll =
    {
        ("Look & Screens", "\uE790"),
        ("Games", "\uE7FC"),
        ("Controller", "\uE7FC"),
        ("Accounts & Add-ons", "\uE710"),
        ("Startup & Modes", "\uE7F4"),
        ("Update & Help", "\uE90F"),
        ("Phone", "\uE8EA"),
        ("Network & Power", "\uE701"),
        ("Screens", "\uE7F4"),
        ("Developer options", "\uE90F"),   // only shown in developer mode
    };
    (string name, string icon)[] Cats => s.DevMode ? CatsAll : CatsAll.Take(CatsAll.Length - 1).ToArray();
    static readonly string[] CatInfo =
    {
        "How Mega Hub + looks and sounds. Changes show straight away.",
        "Which game stores to read and where your games are.",
        "Buttons, the controller mouse and the Guide button bar.",
        "Keys and sign-ins for friends, game info and extras. Keys stay on this PC.",
        "How Mega Hub + starts, Desktop or Shell mode, and who is using it.",
        "Update the app, get help, credits and uninstall.",
        "Pair the Mega Mobile app on your phone or tablet (same home Wi-Fi).",
        "Wi-Fi, Bluetooth, Windows tools and power.",
        "Which screen Couch mode and PC mode use. Found automatically and saved for each mode.",
        "Build details and logs for fixing problems.",
    };

    // Rows are still built in the old groups (ids 0-6); each section picks its rows from them by name and puts them under headings.
    // Old ids: 0 look, 1 startup, 2 games, 3 controller, 4 add-ons, 5 mixed (power etc.), 6 update/developer.
    readonly Dictionary<int, string> heads = new();   // index of the first row of a group -> its heading

    List<Row> RowsFor(int display, List<(string text, string color)> notes)
    {
        heads.Clear();
        var res = new List<Row>();
        void Head(string h) => heads[res.Count] = h;
        void Whole(int id) { res.AddRange(RowsForId(id, notes)); }
        void From(int id, string[] labels, bool withNotes = false)
        {
            var tmp = new List<(string text, string color)>();
            var rr = RowsForId(id, tmp);
            foreach (var l in labels) { var r = rr.FirstOrDefault(x => x.Label == l); if (r != null) res.Add(r); }
            if (withNotes) notes.AddRange(tmp);
        }
        switch (display)
        {
            case 0:
                Head("SCREENS");
                From(0, new[] { "Home layout", "Wallpaper", "Game picture edges", "Tile shape", "Custom background", "Animation speed", "Open backgrounds folder" }, true);
                Head("COLOURS");
                From(0, new[] { "Colour theme", "Top bar icons", "Top banner" });
                Head("GRAPHICS");
                From(5, new[] { "Graphics card for video", "NVIDIA app / graphics driver", "Game upscaling" });
                Head("SOUND");
                From(0, new[] { "Menu sounds" });
                Head("MUSIC");
                From(0, new[] { "Music", "Music folder" });
                break;
            case 1:
                Head("GAMES");
                Whole(2);
                break;
            case 2:
                Head("BUTTONS");
                Whole(3);
                Head("CONTROLLER MOUSE");
                From(5, new[] { "Controller mouse", "Pad buttons", "Controls practice" });
                Head("GUIDE BUTTON BAR");
                From(5, new[] { "Guide button bar: minimize full-screen games", "Guide button bar: pause the game" });
                Head("PAD KEYBOARD LOOK");
                From(5, new[] { "Keyboard key colour", "Keyboard LED glow", "Keyboard font", "Keyboard letters", "Keyboard size" });
                Head("SAFETY");
                From(5, new[] { "Emergency keys (hold 1.5 s to close)" });
                break;
            case 3:
                Head("ACCOUNTS, KEYS AND EXTRAS");
                Whole(4);
                break;
            case 4:
                Head("START");
                From(1, new[] { "Setup assistant", "Ask where to go at start" });
                Head("MODES");
                From(1, new[] { "Desktop mode (normal Windows)", "Shell mode (replaces desktop)", "Sign out now to start Shell mode", "Yes, make it my shell", "Cancel" }, true);
                Head("LOCKDOWN AND DISPLAYS");
                From(5, new[] { "Shell mode: lock Windows key and Alt+Tab", "Windows desktop" });
                Head("PROFILES");
                From(5, new[] { "Profile", "New profile", "Link profile to the signed-in Steam account", "Delete this profile" });
                break;
            case 5:
                Head("UPDATE");
                From(6, new[] { "Build number", "Update Mega Hub +", "Report a problem", "Send feedback", "About this beta" }, true);
                Head("MORE");
                From(5, new[] { "Credits", "Shortcut words", "Quit Mega Hub +", "Uninstall...", "Yes, remove everything", "Cancel" }, confirmUninstall);
                break;
            case 6:
                Head("YOUR PHONE");
                res.Add(new Row("Pair a phone", "Shows your code", ShowCode));
                res.Add(new Row("Paired phones", PhoneLink.PairedCount() + " paired", () => Ask("Paired phones", PhoneLink.PairedCount() + " paired. Forget them all? Each phone then pairs again with a new code.", "Forget all", true, () => { PhoneLink.ForgetAll(); Build(); })));
                res.Add(new Row("Get the app", "Where to download it", () => Ask("Get Mega Mobile", "On your phone open github.com/jjrussellite28-art/Mega-Mobile, then Releases, Beta, MegaMobile.apk. If Windows asks about the firewall the first time, press Allow on private networks.", "OK", false, () => { })));
                Head("NEW HERE?");
                res.Add(new Row("HOW TO ADD THIS  (step by step)", "Tap to read", () => Info("How to play your PC on your phone",
                    "1. On this PC open the Remote tab (Tabs screen), press Streaming server, and press Yes when Windows asks. The first time, Sunshine's page asks you to make its own username and password. Make them yourself.\n\n2. On your phone scan the code below. It downloads Mega Mobile, which has Moonlight built in. Nothing else to install.\n\n3. Open it on the same Wi-Fi and pick this PC. It shows a PIN.\n\n4. Here press Pair a streaming device and type the PIN in the page that opens.\n\n5. Pick Desktop or a game on your phone and play."
                    , "https://github.com/jjrussellite28-art/Mega-Mobile/releases/download/Beta/MegaMobile.apk")));
                break;
            case 7:
                Head("CONNECTIONS");
                res.Add(new Row("Wi-Fi", "Choose a network", () => GameRowStyle.OpenWifi?.Invoke()));
                res.Add(new Row("Bluetooth", "Opens Windows Bluetooth settings", () => { try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); } catch { } }));
                res.Add(new Row("Windows network settings", "VPN, airplane mode and more", () => { try { Process.Start(new ProcessStartInfo("ms-settings:network") { UseShellExecute = true }); } catch { } }));
                Head("PRIVATE BROWSER");
                res.Add(new Row("Block ads and trackers", s.BrowserBlockAds ? "On" : "Off", () => { s.BrowserBlockAds = !s.BrowserBlockAds; s.Save(); Build(); }));
                res.Add(new Row("Block pop-ups", s.BrowserBlockPopups ? "On" : "Off", () => { s.BrowserBlockPopups = !s.BrowserBlockPopups; s.Save(); Build(); }));
                res.Add(new Row("Block downloads", s.BrowserBlockDownloads ? "On" : "Off", () => { s.BrowserBlockDownloads = !s.BrowserBlockDownloads; s.Save(); Build(); }));
                res.Add(new Row("Only open https pages", s.BrowserHttpsOnly ? "On" : "Off", () => { s.BrowserHttpsOnly = !s.BrowserHttpsOnly; s.Save(); Build(); }));
                Head("WINDOWS TOOLS");
                From(5, new[] { "Windows Settings", "Task Manager", "Windows Security quick scan" });
                Head("POWER");
                From(5, new[] { "Lock", "Sleep", "Restart", "Shut down", "Sign out" });
                break;
            case 8:
                {
                    var sl = ScreenPlan.Screens();
                    var names = new List<string> { "Automatic" }; names.AddRange(sl.Select(x => x.N + "  " + x.Name + "  (" + x.W + "x" + x.H + ")" + (x.Primary ? "  main" : "")));
                    int IdxOf(string dev) => Math.Max(0, sl.FindIndex(x => x.Dev == dev) + 1);
                    Head("MODE");
                    res.Add(Pick("Mode now", new[] { "Couch mode  (full screen, controller first)", "PC mode  (normal window)" }, ScreenPlan.Mode(s) == "couch" ? 0 : 1, i =>
                    {
                        var r2 = ScreenPlan.Switch(s, i == 0 ? "couch" : "pc"); status.Text = r2.msg; Build();
                    }));
                    Head("SCREENS");
                    res.Add(Pick("Couch mode shows on", names.ToArray(), IdxOf(s.CouchScreen), i => { status.Text = ScreenPlan.Choose(s, "couch", i).msg; Build(); }));
                    res.Add(Pick("PC mode shows on", names.ToArray(), IdxOf(s.PcScreen), i => { status.Text = ScreenPlan.Choose(s, "pc", i).msg; Build(); }));
                    res.Add(new Row("Identify screens", "Shows a big number on every screen for 3 seconds", () => ScreenPlan.Identify()));
                    res.Add(Pick("Bring Mega Hub + to screen", names.Skip(1).ToArray(), Math.Max(0, ScreenPlan.HereIndex() - 1), i => { status.Text = ScreenPlan.Bring(s, i + 1).msg; Build(); }));
                    Head("WINDOWS MAIN SCREEN");
                    From(0, new[] { "Main screen (Couch mode)" });
                    Head("EXTRAS");
                    From(5, new[] { "Second screen helper" });
                    Head("PROTECTION");
                    string lockNow = !ScreenLock.Enabled(s) ? "Off" : ScreenLock.IsOpen ? "On, unlocked for now" : "On, locked";
                    res.Add(new Row("Screen lock", lockNow, () =>
                    {
                        if (!ScreenLock.Enabled(s)) { OpenLock?.Invoke(true); return; }
                        if (ScreenLock.Blocked(s)) { OpenLock?.Invoke(false); return; }
                        Ask("Screen lock", "Lock it again now, or leave it open until the time runs out?", "Lock now", false, () => { ScreenLock.Close(); Build(); });
                    }));
                    if (ScreenLock.Enabled(s) && !ScreenLock.Blocked(s))
                    {
                        res.Add(new Row("Change combo", "Make a new button combo and keyword", () => OpenLock?.Invoke(true)));
                        res.Add(Pick("Stays unlocked for", ScreenLock.Times.Select(ScreenLock.TimeName).ToArray(), Math.Max(0, Array.IndexOf(ScreenLock.Times, s.LockMinutes)), i => { s.LockMinutes = ScreenLock.Times[i]; s.Save(); Build(); }));
                        res.Add(Pick("The lock covers", new[] { "Screens and modes only", "All of Settings (kids mode)" }, s.LockScope, i => { s.LockScope = i; s.Save(); Build(); }));
                        res.Add(new Row("Turn the lock off", "Removes the combo and keyword", () => Ask("Turn the lock off?", "The combo and keyword are deleted. Anyone can change the screens again.", "Turn off", true, () => { ScreenLock.Reset(s); Build(); })));
                    }
                    notes.Add(("Screens are found automatically. If you change a setting, Mega Hub + asks you to keep it within 15 seconds, otherwise it goes back by itself.", "#9DB8E8"));
                }
                break;
            default:
                Head("DEVELOPER");
                res.Add(new Row("Builds", "Watch the newest GitHub build", () => openBuilds?.Invoke()));
                From(6, new[] { "Built from commit", "Installed on", "Web engine (browser)", "Memory in use", "Send report to GitHub", "Copy log", "Open logs folder", "Open settings folder" });
                break;
        }
        return res;
    }
    static readonly (WallFit v, string name)[] Walls =
    {
        (WallFit.Fill, "Fill the screen"), (WallFit.Crop, "Crop to fit"),
        (WallFit.Fit, "Show whole picture"), (WallFit.Cover, "Cover art (blurred)"),
    };
    static readonly (TileShape v, string name)[] Shapes =
    {
        (TileShape.Short, "3:4 Box cover"), (TileShape.Poster, "2:3 Steam poster"), (TileShape.Square, "1:1 Square"),
        (TileShape.Retro, "4:3 Retro wide"), (TileShape.Slim, "9:16 Slim poster"), (TileShape.Wide, "16:9 Widescreen"),
        (TileShape.Original, "Original shape"),
    };
    const string Icons = "Segoe Fluent Icons, Segoe MDL2 Assets";

    readonly AppSettings s;
    readonly Action back;
    readonly Action applyMode;
    readonly Action? runSetup;
    readonly Action? openPadTest;
    readonly Action? openCodes;
    readonly Action? toggleDesktop;
    readonly Action? openCredits, openBuilds;
    int devTaps; DateTime devLast = DateTime.MinValue;   // press Build number 10 times to switch developer mode on
    readonly TextBlock status = Ui.Text("", 15, true, "#F5C542");
    readonly Border statusBox = new() { IsVisible = false, CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 10), Margin = new Thickness(0, 8, 0, 0), Background = Ui.B("#E60B1A33"), BorderBrush = Ui.B("#F5C542"), BorderThickness = new Thickness(1) };
    ScrollViewer? curScroll;
    double scrollY;
    int lastCat = -1;
    bool confirmUninstall;
    bool confirmShell;
    (string title, string msg, string yes, bool danger, Action act)? dlg;   // the one popup used for every "are you sure"
    readonly List<Border> rowBoxes = new();   // the row boxes, so moving up/down only changes the highlight (no rebuild = no flicker)
    void Mark(int i, bool on) { if (i >= 0 && i < rowBoxes.Count) { rowBoxes[i].Background = Ui.B(on ? "#552A4A86" : "#00000000"); rowBoxes[i].BorderBrush = Ui.B(on ? "#69B8FF" : "#00000000"); } }
    int dlgSel = 1;   // popup: 0 = Yes, 1 = Cancel (Cancel is the safe default)
    // a pop-up list of choices (like Mode in CouchHUD): up/down, A to pick, B to close
    (string title, string[] names, int cur, Action<int> set)? picker;
    int pickIdx;

    Row Pick(string label, string[] names, int cur, Action<int> set) =>
        new(label, names[Math.Clamp(cur, 0, names.Length - 1)], () => { picker = (label, names, cur, set); pickIdx = Math.Clamp(cur, 0, names.Length - 1); Build(); });

    // in-app folder browser (works with the controller): null path = the list of drives
    bool browsing;
    string? browsePath;
    int browseIdx;

    List<(string label, Action act)> BrowseEntries()
    {
        var l = new List<(string, Action)>();
        if (browsePath != null)
        {
            var here = browsePath;
            l.Add(("\u2713  Use this folder", () =>
            {
                if (!s.GameFolders.Contains(here, StringComparer.OrdinalIgnoreCase)) s.GameFolders.Add(here);
                s.Save(); GameLibrary.Reload();
                browsing = false;
                status.Text = "Added. Games found now: " + GameLibrary.Games.Length;
                Build();
            }));
            l.Add(("\u2190  Back", BrowseUp));
            try
            {
                foreach (var d in Directory.EnumerateDirectories(here).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).Take(300))
                {
                    var name = Path.GetFileName(d);
                    try { if ((new DirectoryInfo(d).Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue; } catch { continue; }
                    var dir = d;
                    l.Add(("\U0001F4C1  " + name, () => { browsePath = dir; browseIdx = 0; Build(); }));
                }
            }
            catch { l.Add(("Can't open this folder", () => { })); }
        }
        else
        {
            foreach (var dr in Directory.GetLogicalDrives())
            {
                var drive = dr;
                l.Add(("\U0001F4BE  " + drive, () => { browsePath = drive; browseIdx = 0; Build(); }));
            }
        }
        return l;
    }

    void BrowseUp()
    {
        var parent = browsePath == null ? null : Directory.GetParent(browsePath)?.FullName;
        browsePath = parent;
        browseIdx = 0;
        Build();
    }

    OskPanel? osk;
    string? editing;   // "id" or "secret" while typing a code
    int cat, ri;
    bool inRight;
    List<Row> rows = new();

    public SettingsView(AppSettings s, Action back, Action applyMode, Action? runSetup = null, int startCat = 0, Action? openPadTest = null, Action? openCodes = null, Action? toggleDesktop = null, Action? openCredits = null, Action? openBuilds = null)
    {
        this.runSetup = runSetup;
        this.openPadTest = openPadTest;
        this.openCodes = openCodes;
        this.toggleDesktop = toggleDesktop;
        this.openCredits = openCredits; this.openBuilds = openBuilds;
        cat = startCat;
        // a newer Sunshine was found when the app opened: ask once, Yes or No (the Settings button stays for later)
        if (RemotePlay.AskNow) Loaded += (_, _) =>
        {
            if (!RemotePlay.AskNow) return;
            RemotePlay.AskNow = false;
            Ask("Sunshine update", "A newer version of Sunshine (the streaming server) is out. Update it now? Windows will ask you to press Yes. If you say No, you can still update later in Settings > Phone > Remote play.", "Yes, update", false, async () => { status.Text = "Getting Sunshine..."; var m = await RemotePlay.InstallOrUpdate(); status.Text = m; });
        };
        statusBox.Child = status;
        status.TextWrapping = TextWrapping.Wrap;
        status.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) statusBox.IsVisible = !string.IsNullOrEmpty(status.Text); };
        // mouse wheel scrolls the list, with a soft tick
        PointerWheelChanged += (_, e) =>
        {
            if (curScroll == null || e.Delta.Y == 0) return;
            var max = Math.Max(0, curScroll.Extent.Height - curScroll.Viewport.Height);
            var to = Math.Clamp(curScroll.Offset.Y - e.Delta.Y * 90, 0, max);
            if (Math.Abs(to - curScroll.Offset.Y) > 0.5) { curScroll.Offset = new Vector(0, to); scrollY = to; Sfx.Move(); }
            e.Handled = true;
        };
        this.s = s;
        this.back = back;
        this.applyMode = applyMode;
        Background = Ui.Grad("#080C18", "#0A2460");
        Build();
    }

    List<Row> RowsForId(int c, List<(string text, string color)> notes)
    {
        var r = new List<Row>();
        switch (c)
        {
            case 0:
                var wi = Array.FindIndex(Walls, w => w.v == s.Wall);
                r.Add(Pick("Home layout", new[] { "Dashboard (tabs and poster grid)", "Game Row (one row, big title)", "Library (list and details)", "Poster (big cover)" }, (int)s.Layout, i => { s.Layout = (HomeLayout)i; s.Save(); }));
                r.Add(Pick("Wallpaper", Walls.Select(w => w.name).ToArray(), Math.Max(wi, 0), i => { s.Wall = Walls[i].v; s.Save(); }));
                r.Add(Pick("Game picture edges", new[] { "Black borders (whole picture)", "Soft blurred sides" }, s.SoftEdges ? 1 : 0, i => { s.SoftEdges = i == 1; GameRowStyle.SoftEdges = s.SoftEdges; s.Save(); }));
                var disp = MainScreen.List();
                var dNames = new List<string> { "Don't change (Windows decides)" }; dNames.AddRange(disp.Select(d => d.Name + (d.Primary ? "  - main now" : "")));
                int dAt = Math.Max(0, disp.FindIndex(d => d.Dev == s.MainScreen) + 1);
                r.Add(Pick("Main screen (Couch mode)", dNames.ToArray(), dAt, i => { s.MainScreen = i == 0 ? "" : disp[i - 1].Dev; s.Save(); status.Text = i == 0 ? "Couch mode leaves your screens alone." : "Used next time Couch mode starts. PC mode puts your screens back."; }));
                var si = Array.FindIndex(Shapes, w => w.v == s.Shape);
                r.Add(Pick("Tile shape", Shapes.Select(w => w.name).ToArray(), Math.Max(si, 0), i => { s.Shape = Shapes[i].v; s.Save(); }));
                var bgNames = new List<string> { "None (use the colour theme)" };
                var bgFiles = Backdrops.Names();
                bgNames.AddRange(bgFiles.Select(n => (Backdrops.IsFolder(n) ? "\u25B6 " : "") + n));
                int bgAt = string.IsNullOrEmpty(s.Background) ? 0 : Math.Max(0, bgFiles.IndexOf(s.Background) + 1);
                r.Add(Pick("Custom background", bgNames.ToArray(), bgAt, i => { s.Background = i == 0 ? null : bgFiles[i - 1]; Backdrops.Current = s.Background; s.Save(); }));
                r.Add(Pick("Animation speed", new[] { "12 frames a second", "24 frames a second", "30 frames a second" }, s.BgFps <= 12 ? 0 : s.BgFps >= 30 ? 2 : 1, i => { s.BgFps = i == 0 ? 12 : i == 2 ? 30 : 24; Backdrops.Fps = s.BgFps; s.Save(); }));
                r.Add(new("Open backgrounds folder", "Put your pictures here", () =>
                {
                    try { Backdrops.EnsureFolder(); Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Backdrops.Dir + "\"") { UseShellExecute = true }); }
                    catch (Exception ex) { status.Text = "Could not open the folder: " + ex.Message; Build(); }
                }));
                r.Add(Pick("Colour theme", GameRowStyle.Themes.Select(t => t.name).ToArray(), s.Theme, i => { s.Theme = i; GameRowStyle.ThemeIndex = i; s.Save(); }));
                r.Add(Pick("Menu sounds", new[] { "On", "Off" }, s.SoundsOff ? 1 : 0, i => { s.SoundsOff = i == 1; Sfx.On = !s.SoundsOff; s.Save(); }));
                r.Add(Pick("Music", new[] { "Off", "On (your files)" }, s.MusicOn ? 1 : 0, i => { s.MusicOn = i == 1; s.Save(); Sfx.MusicStart(s.MusicOn); }));
                r.Add(new("Music folder", "Put your mp3 files here", () =>
                {
                    try { Directory.CreateDirectory(Sfx.MusicDir); Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Sfx.MusicDir + "\"") { UseShellExecute = true }); }
                    catch (Exception ex) { status.Text = "Could not open the folder: " + ex.Message; Build(); }
                }));
                r.Add(Pick("Top banner", new[] { "Show with LB (hides after 10 s)", "Always show" }, s.BannerAlways ? 1 : 0, i => { s.BannerAlways = i == 1; s.Save(); }));
                r.Add(Pick("Top bar icons", new[] { "Original", "Glossy pictures" }, s.PictureIcons ? 1 : 0, i => { s.PictureIcons = i == 1; s.Save(); }));
                notes.Add(("Glossy pictures show on the home screen's bell and settings buttons the next time you open it.", "#CCFFFFFF"));
                break;
            case 1:
                {
                    if (runSetup != null) r.Add(new("Setup assistant", "Run the first-time setup again", runSetup));
                    r.Add(new("App desktop mode / App window mode", s.FillScreen ? "App desktop mode: full screen, no title bar or taskbar on top (Windows still runs behind). Press to switch to App window mode." : "App window mode: a normal window. Press to switch to App desktop mode.", () => { s.FillScreen = !s.FillScreen; s.Save(); Build(); }));
                    r.Add(new("Ask where to go at start", s.AskModeAtStart ? "On: Games, Media, YouTube... shows each time" : "Off: opens Games", () => { s.AskModeAtStart = !s.AskModeAtStart; s.Save(); Build(); }));
                    r.Add(new("Desktop mode (normal Windows)", s.ShellMode ? "" : "On", DesktopMode));
                    r.Add(new("Shell mode (replaces desktop)", s.ShellMode ? "On" : "Off", () => Ask("Make Mega Hub + your shell?", "Shell mode replaces your Windows desktop with Mega Hub + the next time you sign in (no taskbar, no Start menu). Switch back any time with Desktop mode. If Mega Hub + ever closes or crashes, the normal desktop comes back by itself.", "Yes, make it my shell", false, EnableShell)));
                    if (s.ShellMode && ShellControl.IsRegistered && ShellControl.ExplorerRunning())
                        r.Add(new("Sign out now to start Shell mode", "", ShellControl.SignOut));
                    notes.Add(("In Shell mode the Windows key, Alt+Tab and Task Manager are blocked. Stuck? Hold Esc + F12 for 2 seconds (or press Ctrl+Alt+Q), or hold Back + Start on the controller for 3 seconds. You get the normal desktop back. Uninstall is always here, no code needed.", "#CCFFFFFF"));
                }
                break;
            case 2:
                r.Add(new("Games found", GameLibrary.Info, null));
                r.Add(new("Steam library", s.UseSteam ? "On" : "Off", () => { s.UseSteam = !s.UseSteam; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("Epic Games", s.UseEpic ? "On" : "Off", () => { s.UseEpic = !s.UseEpic; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("GOG", s.UseGog ? "On" : "Off", () => { s.UseGog = !s.UseGog; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("Xbox app / Microsoft Store", s.UseXbox ? "On" : "Off", () => { s.UseXbox = !s.UseXbox; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("Ubisoft Connect", s.UseUbisoft ? "On" : "Off", () => { s.UseUbisoft = !s.UseUbisoft; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("Rockstar Games", s.UseRockstar ? "On" : "Off", () => { s.UseRockstar = !s.UseRockstar; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("EA app", s.UseEa ? "On" : "Off", () => { s.UseEa = !s.UseEa; s.Save(); GameLibrary.Reload(); Build(); }));
                r.Add(new("Add a game folder", "Pick a folder with your games in it", () => { browsing = true; browsePath = null; browseIdx = 0; Build(); }));
                foreach (var gf in s.GameFolders.ToList())
                {
                    var folder = gf;
                    r.Add(new(folder, "Remove", () => { s.GameFolders.Remove(folder); s.Save(); GameLibrary.Reload(); Build(); }));
                }
                notes.Add(("Each game in its own folder, e.g. D:\\Games\\Retro\\Sonic. Mega Hub + finds the program that starts it. Added games show on the Games tab; closing Settings refreshes the list.", "#CCFFFFFF"));
                break;
            case 3:
                {
                    var opts = new List<string> { "auto" };
                    opts.AddRange(PadIcons.All);
                    var ci = Math.Max(0, opts.IndexOf(s.PadIcons ?? "auto"));
                    r.Add(Pick("Button icons", opts.Select(PadIcons.Pretty).ToArray(), ci, i => { s.PadIcons = opts[i]; s.Save(); }));
                    if (openPadTest != null) r.Add(new("Test your buttons", "See every button light up", openPadTest));
                    notes.Add(("Automatic shows the buttons of the controller you plug in (Xbox, PlayStation, GameCube, Switch and more), and the keyboard when none is connected. Pick one to always use it.", "#CCFFFFFF"));
                }
                break;
            case 4:
                r.Add(new("Plugins", "Each one uses your own key. Keys stay on this PC.", null));
                r.Add(new("Steam web key (friends, playtime, achievements)", SteamApi.Ready(s) ? "Connected" : "Not connected", () => { editing = "steam"; Build(); }));
                r.Add(new("Steam account ID (optional)", string.IsNullOrWhiteSpace(s.SteamId64) ? "Uses the account signed in on this PC" : s.SteamId64!, () => { editing = "steamid"; Build(); }));
                r.Add(new("Xbox friends (OpenXBL key)", string.IsNullOrEmpty(s.XblKey) ? "Not connected" : "Connected", () => { editing = "xbl"; Build(); }));
                r.Add(new("itch.io games (your itch.io API key)", string.IsNullOrEmpty(s.ItchKey) ? "Not connected" : "Connected", () => { editing = "itch"; Build(); }));
                r.Add(new("Discord game status (Application ID)", string.IsNullOrEmpty(s.DiscordAppId) ? "Off" : "On: shows your game on your Discord profile", () => { editing = "drpc"; Build(); }));
                r.Add(new("Disconnect Steam", "", () => { s.SteamKey = null; s.SteamId64 = null; s.Save(); status.Text = "Steam disconnected."; Build(); }));
                r.Add(new("SponsorBlock (YouTube)", s.SponsorSkip ? "On: skips sponsor parts" : "Off", () => { s.SponsorSkip = !s.SponsorSkip; s.Save(); Build(); }));
                r.Add(new("YouTube: family-friendly", s.YtSafe ? "On: age-restricted videos are skipped" : "Off", () => { s.YtSafe = !s.YtSafe; s.Save(); Build(); }));
                r.Add(new("YouTube: DeArrow titles", s.DeArrow ? "On: calmer community titles" : "Off", () => { s.DeArrow = !s.DeArrow; s.Save(); Build(); }));
                r.Add(new("Discord", "Opens from the Apps tile. Set Ctrl+Shift+M / Ctrl+Shift+D in Discord Keybinds.", null));
                r.Add(new("Add your own", "Opens the add-ons folder", () =>
                {
                    try { Directory.CreateDirectory(Addons.Dir); Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Addons.Dir + "\"") { UseShellExecute = true }); }
                    catch (Exception ex) { status.Text = "Could not open the folder: " + ex.Message; Build(); }
                }));
                r.Add(new("Weather city", string.IsNullOrWhiteSpace(s.WeatherCity) ? "Not set" : s.WeatherCity!, () => { editing = "city"; Build(); }));
                r.Add(new("RetroAchievements key", string.IsNullOrWhiteSpace(s.RaKey) ? "Not set (shows new and upcoming sets in News)" : "Set", () => { editing = "ra"; Build(); }));
                r.Add(new("SteamGridDB key", string.IsNullOrWhiteSpace(s.SgdbKey) ? "Not set" : "Set", () => { editing = "sgdb"; Build(); }));
                r.Add(new("Test SteamGridDB", "", () => { status.Text = "Testing..."; Build(); _ = TestSgdb(); }));
                r.Add(new("IGDB Client ID", string.IsNullOrWhiteSpace(s.IgdbId) ? "Not set" : "Set", () => { editing = "id"; Build(); }));
                r.Add(new("IGDB Secret", string.IsNullOrWhiteSpace(s.IgdbSecret) ? "Not set" : "Set", () => { editing = "secret"; Build(); }));
                r.Add(new("Test IGDB connection", "", () => { status.Text = "Testing..."; Build(); _ = TestIgdb(); }));
                r.Add(new("Game info source", s.IgdbOwn ? "My own key (the free service is off)" : "Free service built into Mega Hub +", () =>
                {
                    if (!s.IgdbOwn && (string.IsNullOrWhiteSpace(s.IgdbId) || string.IsNullOrWhiteSpace(s.IgdbSecret))) { status.Text = "Enter your own Client ID and Secret first, then switch."; Build(); return; }
                    s.IgdbOwn = !s.IgdbOwn; s.Save(); status.Text = s.IgdbOwn ? "Now using only your own IGDB key. The free service is off." : "Now using the free service. Your own key is not used."; Build();
                }));
                foreach (var a in Addons.Scan()) r.Add(new(a.Name, a.Info, null));
                notes.Add(("Xbox friends: make a free key at xbl.io and paste it. itch.io: make an API key at itch.io/user/settings/api-keys. Discord game status: make an application at discord.com/developers and paste its Application ID (type nothing to turn it off). Each one is your own and stays on this PC.", "#CCFFFFFF"));
                notes.Add(("Steam: get a free key at steamcommunity.com/dev/apikey and paste it here. Your Steam game list and friends list must be public. The Friends tab then shows friends, playtime and achievements.", "#CCFFFFFF"));
                notes.Add(("SteamGridDB (optional) gives your games sharp wide wallpapers. Make a free account at steamgriddb.com, open Preferences, then API, and paste the key here. Pictures download by themselves.", "#CCFFFFFF"));
                notes.Add(("IGDB (optional) gives your games wide wallpapers and descriptions. Get a free Client ID and Secret at dev.twitch.tv (log in, Register Your Application, category Application Integration), then paste them here. Best choice: use your own key, it is free, takes a few minutes and works better. The free service built into Mega Hub + is only for people who do not want a Twitch account. It is limited and can pause when many people use it, and only game info is affected. Enter your Client ID and Secret, then press Game info source to switch. When your key is on, the free service is never asked.", "#CCFFFFFF"));
                notes.Add(("Add-ons: only ones signed by the owner will load. Plugins (Weather, News and more) will be listed here too.", "#CCFFFFFF"));
                break;
            case 6:
                r.Add(new("Build number", BuildInfo.Version, () =>
                {
                    if (s.DevMode) { status.Text = "You are already a developer."; return; }
                    if ((DateTime.Now - devLast).TotalSeconds > 3) devTaps = 0;
                    devLast = DateTime.Now; devTaps++;
                    if (devTaps >= 10) { s.DevMode = true; s.Save(); devTaps = 0; status.Text = "You are now a developer."; Build(); }
                    else if (devTaps >= 6) status.Text = (10 - devTaps) + (10 - devTaps == 1 ? " more press" : " more presses") + " to become a developer.";
                }));
                if (s.DevMode) r.Add(new("Built from commit", BuildInfo.Commit, null));
                if (s.DevMode) r.Add(new("Installed on", BuildInfo.Installed, null));
                if (s.DevMode) r.Add(new("Web engine (browser)", BuildInfo.WebEngine(), null));
                r.Add(new("Update Mega Hub +", "", DoUpdate));
                if (s.DevMode && DevLoop.Available) r.Add(new("Get newest and restart", "Gets my newest changes, rebuilds and reopens (about a minute)", () => { var e = DevLoop.GetNewest(); if (e != null) status.Text = e; }));
                if (s.DevMode) r.Add(new("Restart app", "Closes and reopens Mega Hub +", () => { var e = DevLoop.Restart(); if (e != null) status.Text = e; }));
                if (s.DevMode) r.Add(new("Memory in use", "Mega Hub +: " + GpuInfo.MemoryMb().ToString("0") + " MB  ·  video player: " + GpuInfo.PlayerMb().ToString("0") + " MB. Press A to refresh.", Build));
                r.Add(new("Report a problem", "Saves a log file on your Desktop to send", () => { try { var f = AppLog.SaveReport(s); status.Text = "Saved: " + f + ". Send that file to report the problem."; } catch (Exception ex) { status.Text = "Could not save the log: " + ex.Message; } Build(); }));
                r.Add(new("Send feedback", "Opens the Mega Hub + community page on GitHub", () => { try { Process.Start(new ProcessStartInfo("https://github.com/jjrussellite28-art/Mega-hub-/discussions") { UseShellExecute = true }); status.Text = "Opened the community page in your browser."; } catch { status.Text = "Could not open the browser."; } Build(); }));
                r.Add(new("About this beta", "Read this first", () => Info("This is a big beta", "Mega Hub + is early. Nothing is final, and a lot of it does not work yet. It is shared only to see if people want it. Please tell us what you think on the community page (Send feedback). It is free: no payment and no donations.", null)));
                if (s.DevMode) r.Add(new("Send report to GitHub", "Opens a ready-made issue; you press Submit", () => { try { AppLog.OpenIssue(s); status.Text = "Opened GitHub. Add what happened, then press Submit new issue."; } catch (Exception ex) { status.Text = "Could not open GitHub: " + ex.Message; } Build(); }));
                if (s.DevMode) r.Add(new("Copy log", "", () => { _ = CopyLog(); }));
                if (s.DevMode) r.Add(new("Open logs folder", "", () => { try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + AppLog.Dir + "\"") { UseShellExecute = true }); } catch { } }));
                if (s.DevMode) r.Add(new("Open settings folder", "", () => { try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Path.GetDirectoryName(AppLog.Dir) + "\"") { UseShellExecute = true }); } catch { } }));
                notes.Add(("After you press Update, come back here: the build number goes up by one when it worked. The list of things still to test is in BUILD_STATUS.md in the repo.", "#CCFFFFFF"));
                break;
            default:
                r.Add(new("Controller mouse", PcTools.MouseOn ? "On (click both sticks to turn off)" : "Off (click both sticks to turn on)", () => { PcTools.ToggleMouse(); Build(); }));
                r.Add(new("Controls practice", "Try every button and see it turn green", () => PcTools.OpenTutorial?.Invoke()));
                r.Add(new("Pad buttons", "Choose what B, X, Y, Menu and View do while the pad is a mouse", () => PcTools.OpenMapPage?.Invoke()));
                r.Add(new("Windows Security quick scan", "", () => { status.Text = PcTools.QuickScan(); Build(); }));
                r.Add(Pick("Keep the controller working (take focus back if it falls to the desktop)", new[] { "On", "Off" }, s.KeepFocus ? 0 : 1, i => { s.KeepFocus = i == 0; s.Save(); }));
                r.Add(Pick("Shell mode: lock Windows key and Alt+Tab", new[] { "On", "Off" }, s.LockKeys ? 0 : 1, i => { s.LockKeys = i == 0; KeyLock.Enabled = s.LockKeys; s.Save(); }));
                r.Add(Pick("Guide button bar: minimize full-screen games", new[] { "On", "Off" }, s.OverlayMinimize ? 0 : 1, i => { s.OverlayMinimize = i == 0; Overlay.MinimizeExclusive = s.OverlayMinimize; s.Save(); }));
                r.Add(Pick("Stop Windows' white button box (pad as mouse)", new[] { "On", "Off" }, GamepadBorder.IsOn() ? 0 : 1, i => { var on = i == 0; status.Text = "Waiting for the Windows admin prompt..."; _ = Task.Run(() => { var m = GamepadBorder.Set(on); Avalonia.Threading.Dispatcher.UIThread.Post(() => { status.Text = m; Build(); }); }); }));
                notes.Add(("Stop Windows' white button box: Windows turns the pad into arrow keys for its own apps, which draws a white box around buttons. This switch tells Windows not to. It changes one Windows value (one admin prompt), may not work on every Windows version, and is undone by switching it Off here or automatically when you uninstall Mega Hub +.", "#CCFFFFFF"));
                r.Add(Pick("Keyboard key colour", PadKeyboard.KeyColours.Select(x => x.name).ToArray(), s.KbKeyColour, i => { s.KbKeyColour = i; s.Save(); }));
                r.Add(Pick("Keyboard LED glow", PadKeyboard.Glows.Select(x => x.name).ToArray(), s.KbGlow, i => { s.KbGlow = i; s.Save(); }));
                r.Add(Pick("Keyboard font", PadKeyboard.Fonts.Select(x => x.name).ToArray(), s.KbFont, i => { s.KbFont = i; s.Save(); }));
                r.Add(Pick("Keyboard letters", PadKeyboard.LabelStyles, s.KbLabels, i => { s.KbLabels = i; s.Save(); }));
                r.Add(Pick("Keyboard size", PadKeyboard.Sizes.Select(x => x.name).ToArray(), s.KbSize, i => { s.KbSize = i; s.Save(); }));
                r.Add(Pick("Guide button bar: pause the game", new[] { "On", "Off" }, s.OverlayFreeze ? 0 : 1, i => { s.OverlayFreeze = i == 0; Overlay.Freeze = s.OverlayFreeze; s.Save(); }));
                r.Add(Pick("Emergency keys (hold 1.5 s to close)", Hatch.KillNames, s.KillKeys, i => { s.KillKeys = i; Hatch.Kill = i; s.Save(); }));
                r.Add(new("Second screen helper", SecondScreenWindow.Current != null ? "On" : "Off", () => { status.Text = SecondScreenWindow.Toggle((TopLevel.GetTopLevel(this) as Window)!, SecondScreenWindow.Current == null); Build(); }));
                r.Add(new("Windows desktop", "Ctrl + Alt + F12 brings Mega Hub + back", () => toggleDesktop?.Invoke()));
                r.Add(new("Credits", "Who made what", () => openCredits?.Invoke()));
                r.Add(new("Shortcut words", "Type # and a word anywhere", () => { openCodes?.Invoke(); }));
                GpuInfo.Load(Build);
                r.Add(new("Graphics card for video", GpuInfo.Cards == null ? "Looking..." : string.IsNullOrEmpty(s.GpuName) ? "Automatic" : s.GpuName!, () =>
                {
                    var l = new List<string> { "" }; if (GpuInfo.Cards != null) l.AddRange(GpuInfo.Cards);
                    var i = Math.Max(0, l.IndexOf(s.GpuName ?? "")); s.GpuName = l[(i + 1) % l.Count] is { Length: > 0 } g ? g : null; s.Save();
                    status.Text = "Saved. It is used the next time you start a video."; Build();
                }));
                r.Add(new("NVIDIA app / graphics driver", "Updates and video upscaling for the browser live there", () =>
                {
                    try
                    {
                        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVIDIA app", "CEF", "NVIDIA app.exe");
                        Process.Start(new ProcessStartInfo(File.Exists(exe) ? exe : "https://www.nvidia.com/en-us/software/nvidia-app/") { UseShellExecute = true });
                    }
                    catch (Exception ex) { status.Text = "Could not open it: " + ex.Message; Build(); }
                }));
                r.Add(new("Game upscaling", "Opens NVIDIA's Image Scaling page. Magpie and DLSS Swapper can be added on the Media home shelf.", () =>
                {
                    try
                    {
                        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "Control Panel Client", "nvcplui.exe");
                        var app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVIDIA app", "CEF", "NVIDIA app.exe");
                        Process.Start(new ProcessStartInfo(File.Exists(app) ? app : File.Exists(exe) ? exe : "https://www.nvidia.com/en-us/software/nvidia-app/") { UseShellExecute = true });
                        status.Text = "Opened NVIDIA. Image Scaling is under Graphics / Global settings.";
                    }
                    catch (Exception ex) { status.Text = "Could not open it: " + ex.Message; }
                    Build();
                }));
                r.Add(new("Windows Settings", "Wi-Fi, Bluetooth, display...", () => RunPower("ms-settings:", null, false)));
                r.Add(new("Task Manager", "See what is running", () => RunPower("taskmgr.exe", null, false)));
                r.Add(new("Lock", "Lock this PC", () => RunPower("rundll32.exe", "user32.dll,LockWorkStation", false)));
                r.Add(new("Sleep", "", () => Ask("Put the PC to sleep?", "The PC goes to sleep now.", "Yes, sleep", true, () => RunPower("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0", false))));
                r.Add(new("Restart", "", () => Ask("Restart the PC?", "Anything not saved will be lost.", "Yes, restart", true, () => RunPower("shutdown.exe", "/r /t 0", false))));
                r.Add(new("Shut down", "", () => Ask("Shut down the PC?", "Anything not saved will be lost.", "Yes, shut down", true, () => RunPower("shutdown.exe", "/s /t 0", false))));
                r.Add(new("Sign out", "", () => Ask("Sign out?", "Anything not saved will be lost.", "Yes, sign out", true, () => RunPower("shutdown.exe", "/l", false))));
                r.Add(Pick("Profile", Profiles.Names.ToArray(), Profiles.Names.IndexOf(Profiles.Active), i => { if (Profiles.Names[i] != Profiles.Active) Profiles.SwitchTo(Profiles.Names[i]); }));
                r.Add(new("New profile", "Starts completely fresh, then asks for its own Steam sign-in", () => { var n = Profiles.Add(); Profiles.SteamSignIn(); Profiles.SwitchTo(n); }));
                r.Add(new("Link profile to the signed-in Steam account", Profiles.SteamOf(Profiles.Active) is { } sa ? "Linked: " + sa : "Not linked", () => { var a = Profiles.CurrentSteamAccount(); if (string.IsNullOrEmpty(a)) status.Text = "Sign in to Steam first, tick Remember me, then press this."; else { Profiles.SetSteam(Profiles.Active, a); status.Text = "Linked to Steam account " + a + "."; } Build(); }));
                if (Profiles.Active != "Main") r.Add(new("Delete this profile", "", () => Ask("Delete this profile?", "The profile and its saved settings are removed.", "Yes, delete it", true, () => { var n = Profiles.Active; Profiles.Remove(n); Profiles.SwitchTo("Main"); })));
                r.Add(new("Update Mega Hub +", "", DoUpdate));
                r.Add(new("Report a problem", "Saves a log file on your Desktop to send", () => { try { var f = AppLog.SaveReport(s); status.Text = "Saved: " + f + ". Send that file to report the problem."; } catch (Exception ex) { status.Text = "Could not save the log: " + ex.Message; } Build(); }));
                if (s.DevMode) r.Add(new("Send report to GitHub", "Opens a ready-made issue; you press Submit", () => { try { AppLog.OpenIssue(s); status.Text = "Opened GitHub. Add what happened, then press Submit new issue."; } catch (Exception ex) { status.Text = "Could not open GitHub: " + ex.Message; } Build(); }));
                if (s.DevMode) r.Add(new("Copy log", "", () => { _ = CopyLog(); }));
                r.Add(new("Quit Mega Hub +", "", () => Environment.Exit(0)));
                r.Add(new("Uninstall...", "", () => Ask("Remove Mega Hub + completely?", "This removes Mega Hub + and everything it saved. Nothing is left behind, and it cannot be undone.", "Yes, remove everything", true, DoUninstall)));
                break;
        }
        return r;
    }

    void Build()
    {
        if (curScroll != null) scrollY = curScroll.Offset.Y;   // keep the place in the list (a click used to jump to the top)
        if (cat != lastCat) { scrollY = 0; lastCat = cat; status.Text = ""; }   // a message belongs to its own section
        (statusBox.Parent as Panel)?.Children.Remove(statusBox);
        Children.Clear();
        RowDefinitions.Clear();
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        RowDefinitions.Add(new RowDefinition(GridLength.Star));

        // top bar
        var clock = Ui.Clock(); clock.FontSize = 22;
        var bar = GameRowStyle.Header(this.s.ShellMode, clock);
        bar.Margin = new Thickness(40, 20, 40, 0);
        Children.Add(bar);

        var body = new Grid { Margin = new Thickness(40, 20, 40, 60), ColumnDefinitions = new ColumnDefinitions("340,*"), RowDefinitions = new RowDefinitions("Auto,*") };
        Grid.SetRow(body, 1);
        Children.Add(body);

        var title = Ui.Text("Settings", 34, true); title.IsVisible = false;
        title.Margin = new Thickness(0, 0, 0, 14);
        Grid.SetColumnSpan(title, 2);
        body.Children.Add(title);

        // left: categories
        var left = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        for (int i = 0; i < Cats.Length; i++)
        {
            int idx = i;
            bool sel = i == cat;
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(new TextBlock { Text = Cats[i].icon, FontFamily = new FontFamily(Icons), FontSize = 22, Foreground = Brushes.White, Width = 44, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(Ui.Text(Cats[i].name, 19, sel));
            var item = new Border
            {
                Padding = new Thickness(18, 10), Margin = new Thickness(0, 0, 0, 2), CornerRadius = new CornerRadius(10),
                Background = Ui.B(sel ? (inRight ? "#22FFFFFF" : "#44408CFF") : "#00000000"),
                BorderBrush = Ui.B(sel && !inRight ? "#4C8DFF" : "#00000000"), BorderThickness = new Thickness(sel ? 2 : 0),
                Child = line,
            };
            item.PointerPressed += (_, _) => { cat = idx; ri = 0; inRight = false; Build(); };
            left.Children.Add(item);
            if (sel) item.AttachedToVisualTree += (_, _) => item.BringIntoView();
        }
        var leftBox = new Border { Background = Ui.B("#CC0C1830"), BorderBrush = Ui.B("#2A3B5C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(10), VerticalAlignment = VerticalAlignment.Top, Child = new ScrollViewer { Content = left, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden } };
        Grid.SetRow(leftBox, 1);
        body.Children.Add(leftBox);

        // right: rows of the chosen category
        var notes = new List<(string text, string color)>();
        rows = RowsFor(cat, notes);
        ri = Math.Clamp(ri, 0, Math.Max(rows.Count - 1, 0));
        Border? selRow = null;
        rowBoxes.Clear();
        var right = new StackPanel();
        // the section title stays put at the top; only the rows scroll (so a short window never cuts the title off)
        var pageHead = new StackPanel { Margin = new Thickness(0, 0, 0, 4) };
        pageHead.Children.Add(Ui.Text(Cats[cat].name, 30, true));
        var subt = Ui.Text(CatInfo[cat], 16, false, "#9DB8E8"); subt.Margin = new Thickness(0, 4, 0, 6); subt.TextWrapping = TextWrapping.Wrap;
        pageHead.Children.Add(subt);
        StackPanel? grp = null;
        for (int i = 0; i < rows.Count; i++)
        {
            int idx = i;
            var row = rows[i];
            if (grp == null || heads.ContainsKey(i))
            {
                if (heads.TryGetValue(i, out var head))
                {
                    var ht = Ui.Text(head, 14, true, "#4ADE80"); ht.Margin = new Thickness(6, 22, 0, 10);
                    right.Children.Add(ht);
                }
                grp = new StackPanel();
                right.Children.Add(new Border { Background = Ui.B("#E614233F"), BorderBrush = Ui.B("#2A3B5C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), ClipToBounds = true, Child = grp });
            }
            bool f = inRight && i == ri;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
            var lab = Ui.Text(row.Label, 19, true); lab.TextWrapping = TextWrapping.Wrap; lab.VerticalAlignment = VerticalAlignment.Center;
            if (Help.TryGetValue(row.Label, out var help))
            {
                var hl = Ui.Text(help, 14, false, "#9FB6D8"); hl.TextWrapping = TextWrapping.Wrap; hl.MaxWidth = 560; hl.HorizontalAlignment = HorizontalAlignment.Left; hl.Margin = new Thickness(0, 4, 0, 0);
                var stk = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; stk.Children.Add(lab); stk.Children.Add(hl);
                g.Children.Add(stk);
            }
            else g.Children.Add(lab);
            var val = Ui.Text(row.Value, 16, false, "#B9CDEA"); val.TextWrapping = TextWrapping.Wrap; val.MaxWidth = 420; val.VerticalAlignment = VerticalAlignment.Center;
            val.Margin = new Thickness(12, 0, 8, 0);
            Grid.SetColumn(val, 1);
            g.Children.Add(val);
            if (row.Act != null)
            {
                var chev = Ui.Text("\u203A", 26, false, "#8FA8D0"); chev.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(chev, 2);
                g.Children.Add(chev);
            }
            var rb = new Border
            {
                Padding = new Thickness(24, 18), MinHeight = 66,
                Background = Ui.B(f ? "#552A4A86" : "#00000000"),
                BorderBrush = Ui.B(f ? "#69B8FF" : "#00000000"), BorderThickness = new Thickness(2),
                Child = g,
            };
            if (f) selRow = rb;
            rowBoxes.Add(rb);
            rb.PointerPressed += (_, _) => { inRight = true; ri = idx; row.Act?.Invoke(); if (row.Act == null) Build(); };
            if (grp.Children.Count > 0) grp.Children.Add(new Border { Height = 1, Background = Ui.B("#22FFFFFF"), Margin = new Thickness(22, 0, 0, 0) });
            grp.Children.Add(rb);
        }
        foreach (var (text, color) in notes)
        {
            var n = Ui.Text(text, 14, false, color);
            n.TextWrapping = TextWrapping.Wrap;
            n.MaxWidth = 640; n.HorizontalAlignment = HorizontalAlignment.Left;
            n.Margin = new Thickness(4, 6, 0, 0);
            right.Children.Add(n);
        }
        if (editing != null)
        {
            var isSecret = editing == "secret";
            var isSgdb = editing == "sgdb";
            var isCity = editing == "city";
            var isFeed = editing == "feed";
            var isRa = editing == "ra"; var isSteam = editing == "steam"; var isSteamId = editing == "steamid"; var isXbl = editing == "xbl"; var isItch = editing == "itch"; var isDrpc = editing == "drpc";
            var box = new TextBox { Text = isRa ? s.RaKey : isXbl ? s.XblKey : isItch ? s.ItchKey : isDrpc ? s.DiscordAppId : isSteam ? s.SteamKey : isSteamId ? s.SteamId64 : isCity ? s.WeatherCity : isFeed ? s.NewsFeed : isSgdb ? s.SgdbKey : isSecret ? s.IgdbSecret : s.IgdbId, Watermark = isRa ? "Paste your RetroAchievements Web API key, then press Enter" : isXbl ? "Paste your OpenXBL key, then press Enter" : isItch ? "Paste your itch.io API key, then press Enter" : isDrpc ? "Paste your Discord Application ID (empty = off), then press Enter" : isSteam ? "Paste your Steam Web API key, then press Enter" : isSteamId ? "Paste your 17-digit Steam ID (empty = automatic), then press Enter" : isCity ? "Type your city (like Buffalo), then press Enter" : isFeed ? "Paste an RSS link for your own news source (empty = News stays blank), then press Enter" : isSgdb ? "Paste the SteamGridDB key, then press Enter" : isSecret ? "Paste the Client Secret, then press Enter" : "Paste the Client ID, then press Enter", FontSize = 17, Margin = new Thickness(0, 12, 0, 0), MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left, PasswordChar = (isRa || isXbl || isItch || isSteam || isSgdb || isSecret) ? '•' : '\0' };   // keys and secrets show as dots
            Action commit = () => { var tx = box.Text?.Trim(); if (isRa) { s.RaKey = string.IsNullOrEmpty(tx) ? null : tx; _ = News.RefreshAsync(s, true); } else if (isXbl) s.XblKey = string.IsNullOrEmpty(tx) ? null : tx; else if (isItch) s.ItchKey = string.IsNullOrEmpty(tx) ? null : tx; else if (isDrpc) s.DiscordAppId = string.IsNullOrEmpty(tx) ? null : tx; else if (isSteam) s.SteamKey = box.Text?.Trim(); else if (isSteamId) s.SteamId64 = string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim(); else if (isCity) { s.WeatherCity = box.Text?.Trim(); _ = Weather.RefreshAsync(s, true); } else if (isFeed) { s.NewsFeed = box.Text?.Trim(); _ = News.RefreshAsync(s, true); } else if (isSgdb) { s.SgdbKey = box.Text?.Trim(); _ = Sgdb.PrefetchAsync(GameLibrary.Games); } else if (isSecret) s.IgdbSecret = box.Text?.Trim(); else s.IgdbId = box.Text?.Trim(); s.Save(); editing = null; osk = null; Build(); };
            Action cancelEdit = () => { editing = null; osk = null; Build(); };
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; commit(); }
                else if (e.Key == Key.Escape) { e.Handled = true; cancelEdit(); }
            };
            right.Children.Add(box);
            osk = new OskPanel(box, commit, cancelEdit);
            right.Children.Add(osk);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => box.Focus());
        }
        var scroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        curScroll = scroll;
        // messages sit under the list, always on screen, not at the end of a long list
        var rightGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        rightGrid.Children.Add(pageHead);
        Grid.SetRow(scroll, 1); rightGrid.Children.Add(scroll);
        Grid.SetRow(statusBox, 2); rightGrid.Children.Add(statusBox);
        var card = new Border { Background = Ui.B("#CC0C1830"), BorderBrush = Ui.B("#2A3B5C"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(26, 18), Child = rightGrid };
        Grid.SetColumn(card, 1);
        Grid.SetRow(card, 1);
        body.Children.Add(card);
        var keepY = scrollY; var focusRow = selRow;
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            scroll.Offset = new Vector(0, keepY);
            focusRow?.BringIntoView();   // the chosen row is always in view
        }, Avalonia.Threading.DispatcherPriority.Loaded);

        if (dlg != null)
        {
            var d = dlg.Value;
            Action yes = d.act;
            Action no = CloseAsk;
            Border Btn(string t, bool on, bool danger, Action a)
            {
                var b = new Border { MinWidth = 190, Padding = new Thickness(22, 12), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand),
                    Background = Ui.B(on ? (danger ? "#8A2A2A" : "#2A5FB8") : "#1B2A47"), BorderBrush = Ui.B(on ? "#FFFFFF" : "#3A4D70"),
                    Child = new TextBlock { Text = t, FontSize = 18, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center } };
                b.PointerPressed += (_, e) => { a(); e.Handled = true; };
                return b;
            }
            var dlgBox = new StackPanel { Spacing = 14, MaxWidth = 620 };
            dlgBox.Children.Add(Ui.Text(d.title, 26, true));
            if (dlgQr != null)
            {
                try
                {
                    var png = new QRCoder.PngByteQRCode(new QRCoder.QRCodeGenerator().CreateQrCode(dlgQr, QRCoder.QRCodeGenerator.ECCLevel.M)).GetGraphic(10);
                    var qr = new Image { Source = new Avalonia.Media.Imaging.Bitmap(new System.IO.MemoryStream(png)), Width = 230, Height = 230, HorizontalAlignment = HorizontalAlignment.Center };
                    dlgBox.Children.Add(new Border { Background = Brushes.White, Padding = new Thickness(10), CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Center, Child = qr });
                }
                catch (Exception ex) { AppLog.Write("qr: " + ex.Message); }
            }
            if (dlgBig != null) { var big = Ui.Text(dlgBig, 72, true, "#69B8FF"); big.HorizontalAlignment = HorizontalAlignment.Center; dlgBox.Children.Add(big); }
            var msg = Ui.Text(d.msg, 16, false, d.danger ? "#FFB0B0" : "#E4EFFF");
            msg.TextWrapping = TextWrapping.Wrap; dlgBox.Children.Add(msg);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, Margin = new Thickness(0, 8, 0, 0) };
            if (dlgInfo) btns.Children.Add(Btn("Back", true, false, no));
            else
            {
                btns.Children.Add(Btn(d.yes, dlgSel == 0, d.danger, () => { dlg = null; dlgBig = null; dlgNo = null; yes(); Build(); }));
                btns.Children.Add(Btn(dlgNo ?? "Cancel", dlgSel == 1, false, no));
            }
            dlgBox.Children.Add(btns);
            dlgBox.Children.Add(Ui.Text(dlgInfo ? "A or B to go back" : "Left / Right to choose, A to confirm, B to cancel", 13, false, "#99FFFFFF"));
            var dim = new Border { Background = Ui.B("#B0050B16"), Child = new Border { Background = Ui.B("#F00C1830"), BorderBrush = Ui.B("#4A6FB5"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(18), Padding = new Thickness(32, 26), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = dlgBox } };
            Grid.SetRowSpan(dim, 2);
            Children.Add(dim);
        }

        if (browsing)
        {
            var entries = BrowseEntries();
            browseIdx = Math.Clamp(browseIdx, 0, Math.Max(entries.Count - 1, 0));
            var list = new StackPanel { Width = 560 };
            list.Children.Add(Ui.Text("Pick the folder with your games", 22, true));
            var where = Ui.Text(browsePath ?? "This PC", 14, false, "#CCFFFFFF");
            where.Margin = new Thickness(0, 4, 0, 12);
            list.Children.Add(where);
            var items = new StackPanel();
            for (int i = 0; i < entries.Count; i++)
            {
                int idx = i; var act = entries[i].act;
                bool on = i == browseIdx;
                var it = new Border
                {
                    Padding = new Thickness(18, 11), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(10),
                    Background = Ui.B(on ? "#55408CFF" : "#22FFFFFF"), BorderBrush = Ui.B(on ? "#4C8DFF" : "#00000000"), BorderThickness = new Thickness(2),
                    Child = Ui.Text(entries[i].label, 16, on),
                };
                it.PointerPressed += (_, e) => { browseIdx = idx; act(); e.Handled = true; };
                items.Children.Add(it);
            }
            var sv = new ScrollViewer { Content = items, MaxHeight = 440, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
            list.Children.Add(sv);
            var bpanel = new Border
            {
                Background = Ui.B("#F0101A33"), BorderBrush = Ui.B("#664C8DFF"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20), Padding = new Thickness(26), Child = list,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                BoxShadow = BoxShadows.Parse("0 10 40 0 #99000000"),
            };
            var bshade = new Grid { Background = Ui.B("#AA000000") };
            bshade.Children.Add(bpanel);
            Grid.SetRowSpan(bshade, 2);
            Children.Add(bshade);
            // keep the highlighted row in view
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (browseIdx < items.Children.Count) items.Children[browseIdx].BringIntoView(); });
        }
        else if (picker != null)
        {
            var (ptitle, names, cur, set) = picker.Value;
            var list = new StackPanel { Width = 420 };
            list.Children.Add(Ui.Text(ptitle, 22, true));
            ((TextBlock)list.Children[0]).Margin = new Thickness(0, 0, 0, 12);
            var items = new StackPanel();
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                bool on = i == pickIdx;
                var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                line.Children.Add(Ui.Text(names[i], 17, on, on ? "#FFFFFF" : "#DDFFFFFF"));
                if (i == cur) { var tick = Ui.Text("\u2713", 18, true, "#7FE3FF"); Grid.SetColumn(tick, 1); line.Children.Add(tick); }
                var it = new Border
                {
                    Padding = new Thickness(18, 12), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(10),
                    Background = Ui.B(on ? "#55408CFF" : "#22FFFFFF"), BorderBrush = Ui.B(on ? "#4C8DFF" : "#00000000"), BorderThickness = new Thickness(2),
                    Child = line,
                };
                it.PointerPressed += (_, e) => { Choose(idx); e.Handled = true; };
                items.Children.Add(it);
            }
            list.Children.Add(new ScrollViewer { Content = items, MaxHeight = 460, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto });
            var panel = new Border
            {
                Background = Ui.B("#F0101A33"), BorderBrush = Ui.B("#664C8DFF"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20), Padding = new Thickness(26), Child = list,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                BoxShadow = BoxShadows.Parse("0 10 40 0 #99000000"),
            };
            var shade = new Grid { Background = Ui.B("#AA000000") };
            shade.Children.Add(panel);
            shade.PointerPressed += (_, _) => { picker = null; Build(); };
            Grid.SetRowSpan(shade, 2);
            Children.Add(shade);
        }
    }

    async System.Threading.Tasks.Task TestSgdb()
    {
        status.Text = await Sgdb.Test();
        Build();
    }

    async System.Threading.Tasks.Task AddFolder()
    {
        try
        {
            var top = TopLevel.GetTopLevel(this);
            if (top == null) return;
            var res = await top.StorageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions { Title = "Pick the folder that holds your games", AllowMultiple = false });
            var path = Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(res.FirstOrDefault());
            if (string.IsNullOrEmpty(path)) return;
            if (!s.GameFolders.Contains(path, StringComparer.OrdinalIgnoreCase)) s.GameFolders.Add(path);
            s.Save(); GameLibrary.Reload();
            status.Text = "Added. Games found now: " + GameLibrary.Games.Length;
        }
        catch (Exception ex) { status.Text = "Could not open the folder picker: " + ex.Message; }
        Build();
    }

    void Choose(int i)
    {
        if (picker == null) return;
        var set = picker.Value.set;
        picker = null;
        set(i);
        Build();
    }

    bool updating;

    void DesktopMode()
    {
        confirmShell = false;
        ShellControl.Disable();
        if (!ShellControl.ExplorerRunning()) ShellControl.StartExplorer();
        s.ShellMode = false; s.Save(); applyMode();
        status.Text = "Desktop mode is on. Windows will start normally.";
        Build();
    }

    string? dlgBig, dlgNo;   // optional big text and own "Cancel" label for the popup
    string? dlgQr; bool dlgInfo;
    void Info(string title, string msg, string? qrUrl = null) { dlg = (title, msg, "Back", false, () => { }); dlgInfo = true; dlgQr = qrUrl; dlgSel = 0; dlgBig = null; dlgNo = null; status.Text = ""; Build(); }
    void Ask(string title, string msg, string yes, bool danger, Action act) { dlg = (title, msg, yes, danger, act); dlgSel = danger ? 1 : 0; dlgInfo = false; dlgQr = null; dlgBig = null; dlgNo = null; status.Text = ""; Build(); }
    // the phone code in a pop-up of its own: big code, New code, Close
    void ShowCode()
    {
        Ask("Pair a phone", "Type this code in the Mega Mobile app, then press Connect.\n\nThis PC: " + PhoneLink.Address() + "  (only needed if the app can't find the PC by itself)", "New code", false, () => { PhoneLink.Regenerate(); ShowCode(); });
        dlgBig = PhoneLink.PrettyCode; dlgNo = "Close"; Build();
    }
    void CloseAsk() { dlg = null; dlgBig = null; dlgNo = null; dlgInfo = false; dlgQr = null; confirmShell = false; confirmUninstall = false; Build(); }

    void EnableShell()
    {
        confirmShell = false;
        if (!ShellControl.Enable())
        {
            status.Text = "Shell mode can only be turned on from the installed copy of Mega Hub +.";
            Build();
            return;
        }
        s.ShellMode = true; s.Save(); applyMode();
        status.Text = "Shell mode is set. It starts the next time you sign in.";
        Build();
    }

    async System.Threading.Tasks.Task CopyLog()
    {
        try
        {
            var text = AppLog.Tail(200);
            var cb = TopLevel.GetTopLevel(this)?.Clipboard;
            if (cb != null && text.Length > 0) { await cb.SetTextAsync(text); status.Text = "Log copied. Paste it to send it."; }
            else status.Text = "Log file is here: " + AppLog.FilePath;
        }
        catch (Exception ex) { status.Text = "Could not copy the log: " + ex.Message; }
        Build();
    }

    internal static void VerifyInstaller(string file, long size, string? digest)
    {
        var fi = new FileInfo(file);
        if (fi.Length < 5_000_000 || (size > 0 && fi.Length != size)) throw new Exception("the download is incomplete");
        var bytes = File.ReadAllBytes(file);
        if (bytes.Length < 2 || bytes[0] != (byte)'M' || bytes[1] != (byte)'Z') throw new Exception("the download is not a Windows program");
        if (digest != null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            var h = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
            if (!h.Equals(digest.Substring(7), StringComparison.OrdinalIgnoreCase)) throw new Exception("the download does not match GitHub's checksum");
        }
    }

    // Downloads the newest installer from GitHub, checks it, runs it quietly, and closes this app so it can be replaced.
    string? pendingPower; DateTime pendingPowerAt;

    // Risky buttons need a second press within 5 seconds.
    void RunPower(string file, string? args, bool guard, string key = "")
    {
        if (guard)
        {
            if (pendingPower != key || (DateTime.UtcNow - pendingPowerAt).TotalSeconds > 5)
            {
                pendingPower = key; pendingPowerAt = DateTime.UtcNow; status.Text = ""; Build();
                return;
            }
            pendingPower = null;
        }
        try
        {
            var psi = new ProcessStartInfo(file) { UseShellExecute = true };
            if (!string.IsNullOrEmpty(args)) psi.Arguments = args;
            Process.Start(psi);
        }
        catch (Exception ex) { status.Text = "Could not do that: " + ex.Message; Build(); }
    }

    void DoUpdate()
    {
        if (updating) return;
        updating = true;
        status.Text = "Checking GitHub for the newest version...";
        Build();
        System.Threading.Tasks.Task.Run(async () =>
        {
            var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MegaHubPlus-Update.exe");
            try
            {
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus-Updater");
                var json = await http.GetStringAsync("https://api.github.com/repos/jjrussellite28-art/Mega-hub-/releases/tags/Beta");
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                string? url = null; long size = 0; string? digest = null;
                foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
                    if (a.GetProperty("name").GetString() == "MegaHubPlus-Setup.exe")
                    {
                        url = a.GetProperty("browser_download_url").GetString();
                        size = a.GetProperty("size").GetInt64();
                        if (a.TryGetProperty("digest", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.String) digest = d.GetString();
                        break;
                    }
                if (url == null) throw new Exception("no installer found on GitHub");
                using (var resp = await http.GetAsync(url))
                {
                    resp.EnsureSuccessStatusCode();
                    await using var fs = File.Create(file);
                    await resp.Content.CopyToAsync(fs);
                }
                VerifyInstaller(file, size, digest);
                AppLog.Write("update: downloaded and checked " + size + " bytes");
                Avalonia.Threading.Dispatcher.UIThread.Post(() => { status.Text = "Installing the update. The screen goes blank and Mega Hub + opens again by itself in about 20 seconds."; Build(); });
                await System.Threading.Tasks.Task.Delay(800);
                Process.Start(new ProcessStartInfo(file, "/VERYSILENT /SUPPRESSMSGBOXES /NOCANCEL /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS") { UseShellExecute = true });
                ShellControl.SkipRestore = true;
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                AppLog.Write("update failed: " + ex.Message);
                try { File.Delete(file); } catch { }
                Avalonia.Threading.Dispatcher.UIThread.Post(() => { updating = false; status.Text = "Update failed: " + ex.Message + " (nothing was changed)"; Build(); });
            }
        });
    }

    // Removes saved data. Removes the program folder too, but only for a real install
    // (never a developer build, and only a folder that is clearly Mega Hub +'s own).
    void DoUninstall()
    {
        ShellControl.Disable();
        if (!ShellControl.ExplorerRunning()) ShellControl.StartExplorer();
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus");
            if (Directory.Exists(data)) Directory.Delete(data, true);
        }
        catch { }

        var baseDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
        var folderName = Path.GetFileName(baseDir);
        bool dev = baseDir.Contains(@"\bin\Debug", StringComparison.OrdinalIgnoreCase)
                || baseDir.Contains(@"\bin\Release", StringComparison.OrdinalIgnoreCase);
        bool ownFolder = folderName.Contains("MegaHubPlus", StringComparison.OrdinalIgnoreCase)
                      || folderName.Contains("Mega Hub Plus", StringComparison.OrdinalIgnoreCase);

        // Installed copy: run the real uninstaller (removes program, shortcuts and registry entry).
        var unins = Path.Combine(baseDir, "unins000.exe");
        if (!dev && File.Exists(unins))
        {
            try { Process.Start(new ProcessStartInfo(unins, "/VERYSILENT") { UseShellExecute = true }); } catch { }
            Environment.Exit(0);
        }

        confirmUninstall = false;
        if (dev || !ownFolder)
        {
            status.Text = "Saved data removed. Program files were left in place because this is a developer build (or not a recognised install folder).";
            Build();
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 4 >nul & rmdir /s /q \"" + baseDir + "\"")
            { CreateNoWindow = true, UseShellExecute = false });
        }
        catch { }
        Environment.Exit(0);
    }

    async System.Threading.Tasks.Task TestIgdb()
    {
        var msg = await Igdb.Test();
        Avalonia.Threading.Dispatcher.UIThread.Post(() => { status.Text = msg; Build(); });
    }

    public bool AtTop => editing == null && !browsing && picker == null && (inRight ? ri == 0 : cat == 0);

    public void OnKey(Key key)
    {
        if (editing != null) { osk?.OnKey(key); return; }
        if (dlg != null)
        {
            if (dlgInfo) { if (key == Key.Enter || key == Key.Space || key == Key.Escape) CloseAsk(); return; }
            if (key == Key.Left || key == Key.Right || key == Key.Up || key == Key.Down) { dlgSel = 1 - dlgSel; Build(); }
            else if (key == Key.Escape) CloseAsk();
            else if (key == Key.Enter || key == Key.Space) { if (dlgSel == 0) { var a = dlg.Value.act; dlg = null; dlgBig = null; dlgNo = null; a(); Build(); } else CloseAsk(); }
            return;
        }
        if (browsing)
        {
            var es = BrowseEntries();
            if (key == Key.Up && browseIdx > 0) browseIdx--;
            else if (key == Key.Down && browseIdx < es.Count - 1) browseIdx++;
            else if (key == Key.Enter || key == Key.Space || key == Key.Right) { if (browseIdx < es.Count) es[browseIdx].act(); return; }
            else if (key == Key.Escape || key == Key.Left) { if (browsePath == null) { browsing = false; Build(); } else BrowseUp(); return; }
            else return;
            Build();
            return;
        }
        if (picker != null)
        {
            var n = picker.Value.names.Length;
            if (key == Key.Up && pickIdx > 0) pickIdx--;
            else if (key == Key.Down && pickIdx < n - 1) pickIdx++;
            else if (key == Key.Enter || key == Key.Space) { Choose(pickIdx); return; }
            else if (key == Key.Escape) picker = null;
            else return;
            Build();
            return;
        }
        if (key == Key.Escape)
        {
            if (inRight) { inRight = false; Build(); }
            else back();
            return;
        }
        if (key == Key.PageUp && cat > 0) { cat--; ri = 0; inRight = false; Build(); return; }   // LB: previous section
        if (key == Key.PageDown && cat < Cats.Length - 1) { cat++; ri = 0; inRight = false; Build(); return; }   // RB: next section
        if (!inRight)
        {
            if (key == Key.Up && cat > 0) { cat--; ri = 0; }
            else if (key == Key.Down && cat < Cats.Length - 1) { cat++; ri = 0; }
            else if ((key == Key.Right || key == Key.Enter || key == Key.Space) && rows.Count > 0) { inRight = true; ri = 0; }
            else return;
            Build();
            return;
        }
        if ((key == Key.Up && ri > 0) || (key == Key.Down && ri < rows.Count - 1))
        {
            // just move the highlight; the list itself is not rebuilt, so nothing flickers or jumps
            int old = ri; ri += key == Key.Up ? -1 : 1;
            if (rowBoxes.Count == rows.Count) { Mark(old, false); Mark(ri, true); rowBoxes[ri].BringIntoView(); return; }
            Build(); return;
        }
        else if (key == Key.Up || key == Key.Down) return;
        else if (key == Key.Left) inRight = false;
        else if (key == Key.Enter || key == Key.Space) { rows[ri].Act?.Invoke(); return; }
        else return;
        Build();
    }
}
