using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Controller battery: reads the level the pad reports (empty / low / medium / full), turns it into an estimated percent,
// learns how long each level lasts on this controller to get closer, and raises notices (plugged in, low, gone to sleep).
public static class PadBattery
{
    [StructLayout(LayoutKind.Sequential)] struct BatInfo { public byte Type; public byte Level; }
    [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte devType, out BatInfo info);

    public static int Level = -1;        // 0 empty, 1 low, 2 medium, 3 full, -1 not reported
    public static bool Wired;            // plugged in by cable (or the pad says so)
    public static bool Charging;         // wired, or the level went up
    public static event Action? Changed;

    static string kind = "Xbox";
    static DateTime levelSince = DateTime.UtcNow, nextRead = DateTime.MinValue;
    static bool levelFromStart;          // we saw this level begin (so its length can be learned)
    static bool lowWarned, wasConnected, wasWired;
    static Dictionary<string, double[]>? learned;   // per controller kind: average minutes spent in level 3, 2, 1
    static readonly double[] Fallback = { 0, 30, 25, 25 };   // minutes if nothing is learned: only used to move inside a band

    static string File => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "battery.json");

    // called from the controller loop every tick; reads at most every 4 seconds
    public static void Tick(bool connected, string padKind, int slot, int sdlLevel)
    {
        try
        {
            if (connected != wasConnected)
            {
                if (connected) { kind = padKind; Notify("Controller connected", Describe()); }
                else
                {
                    var why = Level == 0 ? "Its battery ran out. Plug it in." : Level == 1 ? "Battery was low. It may have run out." : "It went to sleep or was unplugged.";
                    Notify("Controller disconnected", why);
                    Level = -1; Wired = false; Charging = false; Changed?.Invoke();
                }
                wasConnected = connected;
            }
            if (!connected || DateTime.UtcNow < nextRead) return;
            nextRead = DateTime.UtcNow.AddSeconds(4);
            kind = padKind;
            int lvl = -1; bool wired = false;
            if (slot >= 0 && XInputGetBatteryInformation(slot, 0, out var bi) == 0)
            {
                if (bi.Type == 1) wired = true;
                else if (bi.Type == 2 || bi.Type == 3) lvl = Math.Min(3, (int)bi.Level);
            }
            else if (sdlLevel >= 0)
            {
                // SDL levels: 0 unknown, 1 empty, 2 low, 3 medium, 4 full, 5 wired
                if (sdlLevel == 5) wired = true; else if (sdlLevel >= 1 && sdlLevel <= 4) lvl = sdlLevel - 1;
            }
            Apply(lvl, wired);
        }
        catch (Exception ex) { AppLog.Write("battery: " + ex.Message); }
    }

    static void Apply(int lvl, bool wired)
    {
        bool changed = lvl != Level || wired != Wired;
        if (wired && !wasWired) Notify("Controller plugged in", "It is charging over the cable.");
        if (lvl >= 0 && Level >= 0 && lvl != Level)
        {
            if (lvl > Level) { Charging = true; Notify("Controller charging", "Battery level went up."); }
            else
            {
                Charging = false;
                if (levelFromStart && Level > 0) Learn(Level, (DateTime.UtcNow - levelSince).TotalMinutes);
            }
            levelFromStart = true; levelSince = DateTime.UtcNow;
        }
        else if (Level < 0 && lvl >= 0) { levelFromStart = false; levelSince = DateTime.UtcNow; }
        if (wired) Charging = true; else if (lvl >= 0 && lvl == Level && !Charging) { }
        if (!wired && wasWired) Charging = false;
        wasWired = wired; Wired = wired; Level = lvl >= 0 ? lvl : (wired ? Level : -1);
        if (lvl > 1 || wired) lowWarned = false;
        if (lvl >= 0 && lvl <= 1 && !wired && !lowWarned)
        {
            lowWarned = true;
            Notify(lvl == 0 ? "Controller battery almost empty" : "Controller battery low", "Plug it in soon.  " + Text());
        }
        if (changed) Changed?.Invoke();
    }

    static void LoadLearned()
    {
        if (learned != null) return;
        try { learned = JsonSerializer.Deserialize<Dictionary<string, double[]>>(System.IO.File.ReadAllText(File)) ?? new(); } catch { learned = new(); }
    }

    static void Learn(int level, double minutes)
    {
        if (minutes < 2 || minutes > 600 || level < 1 || level > 3) return;
        LoadLearned();
        if (!learned!.TryGetValue(kind, out var a) || a.Length < 4) a = new double[] { 0, 0, 0, 0 };
        a[level] = a[level] <= 0 ? minutes : a[level] * 0.6 + minutes * 0.4;   // newer sessions count more
        learned[kind] = a;
        try { Directory.CreateDirectory(Path.GetDirectoryName(File)!); System.IO.File.WriteAllText(File, JsonSerializer.Serialize(learned)); } catch { }
    }

    // each reported level covers a band of charge; inside it we move down as time passes
    static readonly (int hi, int lo)[] Band = { (8, 0), (33, 8), (66, 33), (100, 66) };

    public static int Percent()
    {
        if (Level < 0) return -1;
        var (hi, lo) = Band[Level];
        double frac = 0.5;
        if (!Charging && Level > 0)
        {
            LoadLearned();
            double len = learned!.TryGetValue(kind, out var a) && a.Length > Level && a[Level] > 0 ? a[Level] : Fallback[Level];
            double el = (DateTime.UtcNow - levelSince).TotalMinutes;
            frac = levelFromStart ? Math.Clamp(el / len, 0, 0.95) : Math.Clamp(0.4 + el / len * 0.6, 0.4, 0.95);
        }
        return (int)Math.Round(hi - (hi - lo) * frac);
    }

    public static string Text()
    {
        if (Wired && Level < 0) return "Plugged in";
        if (Level < 0) return "Battery not reported";
        var t = "~" + Percent() + "%";
        if (Charging) t += " charging";
        else if (Level >= 1)
        {
            LoadLearned();
            if (learned!.TryGetValue(kind, out var a) && a.Length > Level && a[Level] > 0)
            {
                double left = a[Level] * (1 - Math.Clamp((DateTime.UtcNow - levelSince).TotalMinutes / a[Level], 0, 0.95));
                for (int l = Level - 1; l >= 1; l--) left += a[l] > 0 ? a[l] : Fallback[l];
                t += "  ~" + (left >= 60 ? (int)(left / 60) + "h " + (int)(left % 60) + "m" : (int)left + "m") + " left";
            }
        }
        return t;
    }

    static string Describe() => Text();

    // small battery chip for banners
    public static Control Chip()
    {
        var txt = Ui.Text("", 18, true, "#FFFFFF");
        var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B("#668BC4FF"), Background = Ui.B("#22FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = txt };
        void Upd()
        {
            box.IsVisible = Level >= 0 || Wired;
            txt.Text = (Charging ? "⚡ " : "🎮 ") + Text();
            txt.Foreground = Ui.B(!Charging && Level >= 0 && Level <= 1 ? "#FF8A7A" : "#FFFFFF");
        }
        Action h = () => Dispatcher.UIThread.Post(Upd);
        Changed += h;
        box.DetachedFromVisualTree += (_, _) => Changed -= h;
        var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        tm.Tick += (_, _) => Upd();
        box.AttachedToVisualTree += (_, _) => { Changed -= h; Changed += h; tm.Start(); Upd(); };
        box.DetachedFromVisualTree += (_, _) => tm.Stop();
        Upd();
        return box;
    }

    // a notice that shows on top of everything (even a windowed or borderless full-screen game), without taking focus
    public static void Notify(string title, string body)
    {
        AppLog.Write("controller: " + title + " - " + body);
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                var sc = (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.MainWindow?.Screens?.Primary;
                var wa = sc?.WorkingArea ?? new PixelRect(0, 0, 1920, 1080);
                double sf = sc?.Scaling ?? 1;
                var card = new Border
                {
                    CornerRadius = new CornerRadius(14), Background = Ui.B("#F2141A24"), BorderBrush = Ui.B("#668BC4FF"), BorderThickness = new Thickness(2), Padding = new Thickness(18, 12), Margin = new Thickness(6),
                    Child = new StackPanel { Spacing = 2, Children = { Ui.Text(title, 22, true), Ui.Text(body, 17, false, "#CFD8E6") } },
                };
                var w = new Window
                {
                    SystemDecorations = SystemDecorations.None, Background = Brushes.Transparent, TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent },
                    ShowInTaskbar = false, Topmost = true, CanResize = false, ShowActivated = false, Focusable = false,
                    WindowStartupLocation = WindowStartupLocation.Manual, Width = 460, Height = 110, Content = card,
                };
                w.Position = new PixelPoint(wa.X + wa.Width - (int)(480 * sf), wa.Y + (int)(20 * sf));
                w.Show();
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                t.Tick += (_, _) => { t.Stop(); try { w.Close(); } catch { } };
                t.Start();
            }
            catch (Exception ex) { AppLog.Write("battery notice: " + ex.Message); }
        });
    }
}
