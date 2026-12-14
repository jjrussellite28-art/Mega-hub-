using System.Runtime.InteropServices;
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
    static bool connectedNow => wasConnected;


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

    // bars only: the real step the controller reports, no guessed percentage
    public static string Text()
    {
        if (Level < 0) return Wired ? "Plugged in" : "Battery: unavailable";
        var bars = new string('▮', Level + 1) + new string('▯', 3 - Level);
        var name = Level == 3 ? "Full" : Level == 2 ? "Medium" : Level == 1 ? "Low" : "Empty";
        return bars + " " + name + (Charging ? "  charging" : "");
    }

    static string Describe() => Text();

    // small battery chip for banners
    public static Control Chip()
    {
        var txt = Ui.Text("", 18, true, "#FFFFFF");
        var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B("#668BC4FF"), Background = Ui.B("#22FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = txt };
        void Upd()
        {
            box.IsVisible = Level >= 0 || Wired || connectedNow;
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
        Notices.Add(title, body);
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                var mw = (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.MainWindow;
                var sc = (mw != null ? mw.Screens?.ScreenFromWindow(mw) : null) ?? mw?.Screens?.Primary;   // the screen Mega Hub + is on (the TV), not always the main one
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
                w.Position = new PixelPoint(wa.X + wa.Width - (int)((460 + 24) * sf), wa.Y + (int)(20 * sf));   // the whole card (460 wide) plus a margin stays inside that screen
                w.Show();
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                t.Tick += (_, _) => { t.Stop(); try { w.Close(); } catch { } };
                t.Start();
            }
            catch (Exception ex) { AppLog.Write("battery notice: " + ex.Message); }
        });
    }
}
