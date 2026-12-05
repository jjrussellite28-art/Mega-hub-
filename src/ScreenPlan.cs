using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace MegaHubPlus;

// Screens: finds the screens by itself, remembers which one Couch mode and PC mode use, moves Mega Hub + there,
// flashes numbers on every screen, and can undo a change after 15 seconds if nobody keeps it. The phone uses the same calls.
public static class ScreenPlan
{
    public static Window? Main;                                   // set by MainWindow
    public static AppSettings? St;                                // the app's own settings object (shared, so nothing is overwritten)
    public static Action<Action, Action>? ShowKeep;               // (keep, undo): puts the "Keep these screens?" panel up
    public static Action? HideKeep;
    static Action? pendingKeep, pendingUndo;
    static DispatcherTimer? undoTimer;
    public static bool Pending => pendingKeep != null;

    // the Windows name of a screen (like \\.\DISPLAY2), matched by where it sits, so it is the same name Windows Settings uses
    static string DevOf(Screen sc, List<MainScreen.Disp> names) =>
        names.FirstOrDefault(d => d.X == sc.Bounds.X && d.Y == sc.Bounds.Y)?.Dev ?? sc.DisplayName ?? "";

    public record Info(int N, string Dev, string Name, int W, int H, bool Primary);

    public static List<Info> Screens()
    {
        var l = new List<Info>();
        var w = Main; if (w == null) return l;
        var names = MainScreen.List(); int n = 0;
        foreach (var sc in w.Screens.All)
        {
            n++;
            var dev = DevOf(sc, names);
            var d = names.FirstOrDefault(x => x.Dev == dev);
            var nm = d != null ? d.Name.Split("  (")[0] : "Screen " + n;
            if (string.IsNullOrWhiteSpace(nm)) nm = "Screen " + n;
            l.Add(new Info(n, dev, nm, sc.Bounds.Width, sc.Bounds.Height, sc.IsPrimary));
        }
        return l;
    }

    public static string Mode(AppSettings st) => st.ScreenMode == "couch" ? "couch" : "pc";

    static Screen? Find(string dev)
    {
        if (string.IsNullOrEmpty(dev) || Main == null) return null;
        var names = MainScreen.List();
        return Main.Screens.All.FirstOrDefault(s => DevOf(s, names) == dev);
    }

    static Screen? Target(AppSettings st, string mode)
    {
        var w = Main; if (w == null) return null;
        var found = Find(mode == "couch" ? st.CouchScreen : st.PcScreen);
        if (found != null) return found;
        return mode == "couch" ? (w.Screens.Primary ?? w.Screens.All.FirstOrDefault()) : (w.Screens.ScreenFromWindow(w) ?? w.Screens.Primary);
    }

    // start picker: the TV is the screen picked for Couch mode, else the biggest screen; the PC screen is the other one
    static Screen? TvScreen(AppSettings st)
    {
        var w = Main; if (w == null) return null;
        var found = Find(st.CouchScreen); if (found != null) return found;
        return w.Screens.All.OrderByDescending(s => (long)s.Bounds.Width * s.Bounds.Height).ThenBy(s => s.IsPrimary ? 1 : 0).FirstOrDefault();
    }
    static Screen? LaptopScreen(AppSettings st)
    {
        var w = Main; if (w == null) return null;
        var found = Find(st.PcScreen); if (found != null) return found;
        var tv = TvScreen(st);
        return w.Screens.All.FirstOrDefault(s => tv == null || s.Bounds.X != tv.Bounds.X || s.Bounds.Y != tv.Bounds.Y) ?? tv;
    }
    public static void PlaceStart(AppSettings st, string mode)
    {
        var t = mode == "couch" ? TvScreen(st) : LaptopScreen(st);
        if (t != null) Place(t, mode == "couch", false);
    }

    public static string Role(AppSettings st, Info i)
    {
        var parts = new List<string>();
        var names = MainScreen.List();
        var c = Target(st, "couch"); var p = Target(st, "pc");
        if (c != null && DevOf(c, names) == i.Dev) parts.Add("Couch mode");
        if (p != null && DevOf(p, names) == i.Dev) parts.Add("PC mode");
        return parts.Count == 0 ? "" : string.Join(" and ", parts) + " shows here";
    }

    public static int HereIndex()
    {
        var w = Main; if (w == null) return 0;
        var sc = w.Screens.ScreenFromWindow(w);
        var all = w.Screens.All.ToList();
        return sc == null ? 0 : all.FindIndex(s => s.Bounds.X == sc.Bounds.X && s.Bounds.Y == sc.Bounds.Y) + 1;
    }

    // puts the window on that screen: Couch = full screen with no frame, PC = a normal maximised window
    static void Place(Screen target, bool full, bool shell)
    {
        var w = Main; if (w == null) return;
        void Fit()
        {
            try
            {
                var k = target.Scaling > 0 ? target.Scaling : 1.0;
                w.WindowState = WindowState.Normal;
                w.SystemDecorations = full ? SystemDecorations.None : SystemDecorations.Full;
                w.Topmost = full || shell;
                if (full)
                {
                    w.Position = target.Bounds.Position;
                    w.Width = target.Bounds.Width / k; w.Height = target.Bounds.Height / k;
                }
                else
                {
                    w.Position = new PixelPoint(target.WorkingArea.X + 40, target.WorkingArea.Y + 40);
                    w.Width = Math.Max(800, target.WorkingArea.Width / k - 80); w.Height = Math.Max(500, target.WorkingArea.Height / k - 80);
                    w.WindowState = WindowState.Maximized;
                }
            }
            catch { }
        }
        Fit();
        DispatcherTimer.RunOnce(Fit, TimeSpan.FromMilliseconds(400));
        DispatcherTimer.RunOnce(Fit, TimeSpan.FromMilliseconds(1500));
    }

    static void Apply(AppSettings st, string mode)
    {
        st.ScreenMode = mode; st.Save();
        if (mode == "couch") { if (!string.IsNullOrEmpty(st.MainScreen)) { try { MainScreen.MakeMain(st, st.MainScreen); } catch { } } }
        else { try { MainScreen.Restore(st); } catch { } }
        var t = Target(st, mode);
        if (t != null) Place(t, mode == "couch", st.ShellMode);
    }

    // at start: put Mega Hub + back on the saved screen (only once the Screens page was used, and not in real Shell mode)
    public static void Reapply(AppSettings st)
    {
        if (st.ShellMode) return;
        // no mode saved yet, but a TV screen was picked: open on the TV (this is what the old start picker did)
        if (string.IsNullOrEmpty(st.ScreenMode)) { if (!string.IsNullOrEmpty(st.CouchScreen)) PlaceStart(st, "couch"); return; }
        var t = Target(st, st.ScreenMode); if (t != null) Place(t, st.ScreenMode == "couch", false);
    }

    public static (bool ok, string msg) Switch(AppSettings st, string mode)
    {
        if (Main == null) return (false, "Mega Hub + is not ready yet.");
        if (ScreenLock.Blocked(st)) return (false, "Screens are locked. On the PC open Settings > Screens > Screen lock.");
        if (mode != "couch" && mode != "pc") return (false, "Unknown mode.");
        if (Pending) return (false, "Answer the Keep question on the PC first.");
        if (Mode(st) == mode && !string.IsNullOrEmpty(st.ScreenMode)) return (true, "Already in that mode.");
        var prev = Mode(st); var prevSet = st.ScreenMode;
        Apply(st, mode);
        Ask(() => { }, () => { Apply(st, prev); if (string.IsNullOrEmpty(prevSet)) { st.ScreenMode = ""; st.Save(); } });
        return (true, "Switched. Keep it within 15 seconds or it goes back.");
    }

    // the screen for a mode (n = number in the list, 0 = automatic)
    public static (bool ok, string msg) Choose(AppSettings st, string mode, int n)
    {
        if (ScreenLock.Blocked(st)) return (false, "Screens are locked. On the PC open Settings > Screens > Screen lock.");
        var l = Screens();
        var dev = n <= 0 || n > l.Count ? "" : l[n - 1].Dev;
        if (mode == "couch") st.CouchScreen = dev; else st.PcScreen = dev;
        st.Save();
        if (Mode(st) == mode && !string.IsNullOrEmpty(st.ScreenMode)) { var t = Target(st, mode); if (t != null) Place(t, mode == "couch", st.ShellMode); }
        return (true, "Saved.");
    }

    public static (bool ok, string msg) Bring(AppSettings st, int n)
    {
        var w = Main; if (w == null) return (false, "Mega Hub + is not ready yet.");
        var all = w.Screens.All.ToList();
        if (n < 1 || n > all.Count) return (false, "That screen is not there.");
        Place(all[n - 1], Mode(st) == "couch" && !string.IsNullOrEmpty(st.ScreenMode) || st.ShellMode, st.ShellMode);   // only moves the window, saves nothing
        return (true, "Moved.");
    }

    static void Ask(Action keep, Action undo)
    {
        pendingKeep = () => { Clear(); keep(); }; pendingUndo = () => { Clear(); undo(); };
        undoTimer?.Stop();
        undoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(16) };
        undoTimer.Tick += (_, _) => { undoTimer?.Stop(); Undo(); };
        undoTimer.Start();
        ShowKeep?.Invoke(Keep, Undo);
    }

    static void Clear() { undoTimer?.Stop(); pendingKeep = null; pendingUndo = null; HideKeep?.Invoke(); }
    public static void Keep() { var a = pendingKeep; a?.Invoke(); }
    public static void Undo() { var a = pendingUndo; a?.Invoke(); }

    // big numbers on every screen for 3 seconds
    public static void Identify()
    {
        var w = Main; if (w == null) return;
        int n = 0;
        foreach (var sc in w.Screens.All)
        {
            n++;
            var k = sc.Scaling > 0 ? sc.Scaling : 1.0;
            var t = Ui.Text(n.ToString(), 260, true, "#FFFFFF"); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
            var win = new Window
            {
                SystemDecorations = SystemDecorations.None, ShowInTaskbar = false, Topmost = true, ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual, Position = sc.Bounds.Position,
                Width = sc.Bounds.Width / k, Height = sc.Bounds.Height / k, Background = Ui.B("#CC0B2A5A"), Content = t,
            };
            win.Show();
            DispatcherTimer.RunOnce(() => { try { win.Close(); } catch { } }, TimeSpan.FromSeconds(3));
        }
    }
}
