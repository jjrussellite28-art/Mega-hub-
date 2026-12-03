using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// One overlay for everything (like the Game Bar): opened with the Guide button (or LB+RB+Start held while in a game).
// A slim bar over a dimmed screen. Whatever is behind gets no input; a running game is paused while the bar is open (can be switched off).
public static class Overlay
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport("user32.dll")] static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }

    public static bool MinimizeExclusive = true;   // a true exclusive full-screen game cannot be drawn over: minimize it while the bar is open
    static IntPtr targetWnd;
    static bool minimized;
    public static bool Freeze = true;          // pause the game while the bar is open
    public static Action? GoHome, OpenSettings, OpenWifi; // set by the main window
    public static Func<bool>? FocusLocked; public static Action? ToggleFocus;   // "Force mode": take focus back when it falls to the desktop
    static OverlayWindow? win;
    static int targetPid;
    static bool suspended;
    static readonly List<int> frozen = new();
    static DispatcherTimer? watchdog;
    public static bool IsOpen => win != null;

    static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    { "explorer", "dwm", "winlogon", "csrss", "services", "svchost", "system", "idle", "searchhost", "startmenuexperiencehost", "shellexperiencehost", "applicationframehost", "textinputhost", "lockapp", "taskmgr", "sihost", "fontdrvhost" };

    public static bool OurInFront()
    {
        try { GetWindowThreadProcessId(GetForegroundWindow(), out var pid); return pid == (uint)Environment.ProcessId; } catch { return false; }
    }

    public static void Toggle() { if (win != null) Close(); else Open(); }

    static void Open()
    {
        try
        {
            var fg = GetForegroundWindow();
            GetWindowThreadProcessId(fg, out var pid);
            bool ours = pid == (uint)Environment.ProcessId;
            targetPid = ours ? 0 : (int)pid;
            targetWnd = fg; minimized = false;
            // Windows says "3" when a game owns the screen exclusively (Direct3D full screen)
            bool exclusive = false;
            try { exclusive = !ours && SHQueryUserNotificationState(out var qs) == 0 && qs == 3; } catch { }
            if (exclusive && MinimizeExclusive) { ShowWindow(fg, 6); minimized = true; }   // before the pause, so the window can answer
            if (targetPid != 0 && Freeze)
            {
                if (minimized) { var pid2 = targetPid; var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; d.Tick += (_, _) => { d.Stop(); if (win != null) Suspend(pid2); }; d.Start(); }
                else Suspend(targetPid);
            }

            // the screen the game is on
            var mi = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
            var mon = MonitorFromWindow(fg, 2);
            if (mon == IntPtr.Zero || !GetMonitorInfo(mon, ref mi)) { mi.Monitor = new RECT { L = 0, T = 0, R = 1920, B = 1080 }; }
            double scale = Math.Max(1, GetDpiForSystem() / 96.0);
            win = new OverlayWindow(new PixelPoint(mi.Monitor.L, mi.Monitor.T), (mi.Monitor.R - mi.Monitor.L) / scale, (mi.Monitor.B - mi.Monitor.T) / scale, targetPid != 0);
            Gamepad.Intercept = k => win?.OnKey(k) ?? false;
            win.Show(); win.Activate();
            // safety: never leave a game paused for more than 10 minutes
            watchdog?.Stop();
            watchdog = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
            watchdog.Tick += (_, _) => Close();
            watchdog.Start();
        }
        catch (Exception e) { AppLog.Write("overlay open: " + e.Message); Close(); }
    }

    public static void Close(bool restoreGame = true)
    {
        Gamepad.Intercept = null;
        watchdog?.Stop();
        ResumeAll();
        var w = win; win = null;
        try { w?.Close(); } catch { }
        if (minimized) { minimized = false; if (restoreGame) try { ShowWindow(targetWnd, 9); } catch { } }   // bring the game back
    }

    static void Suspend(int pid)
    {
        try
        {
            var p = Process.GetProcessById(pid);
            if (Protected.Contains(p.ProcessName)) return;
            // every process of the app, so launchers and multi-process apps freeze completely
            foreach (var q in Process.GetProcessesByName(p.ProcessName))
            {
                var h = OpenProcess(0x0800, false, q.Id);
                if (h == IntPtr.Zero) continue;
                if (NtSuspendProcess(h) == 0) { suspended = true; frozen.Add(q.Id); }
                CloseHandle(h);
            }
        }
        catch (Exception e) { AppLog.Write("overlay pause: " + e.Message); }
    }

    // called on close, on exit and on a crash: the game must never stay paused
    public static void ResumeAll()
    {
        if (!suspended || targetPid == 0) return;
        foreach (var id in frozen.ToList())
        {
            try { var h = OpenProcess(0x0800, false, id); if (h != IntPtr.Zero) { NtResumeProcess(h); CloseHandle(h); } } catch { }
        }
        frozen.Clear();
        suspended = false;
    }

    // ---- what the buttons do ----
    internal static void Resume() => Close();
    internal static void Home() { Close(false); GoHome?.Invoke(); }
    internal static void Settings() { Close(false); OpenSettings?.Invoke(); }
    internal static void WiFi() { Close(false); if (OpenWifi != null) OpenWifi(); else try { Process.Start(new ProcessStartInfo("ms-settings:network-wifi") { UseShellExecute = true }); } catch { } }
    internal static void Switch()
    {
        Close(false);
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        t.Tick += (_, _) => { t.Stop(); keybd_event(0x12, 0, 0, UIntPtr.Zero); keybd_event(0x09, 0, 0, UIntPtr.Zero); keybd_event(0x09, 0, 2, UIntPtr.Zero); keybd_event(0x12, 0, 2, UIntPtr.Zero); };
        t.Start();
    }
    internal static void VolumeKey(int dir) { byte vk = dir == 0 ? (byte)0xAD : dir > 0 ? (byte)0xAF : (byte)0xAE; keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }
    internal static bool HasGame => targetPid != 0;
    internal static void CloseGame()
    {
        var pid = targetPid;
        Close(false);
        if (pid == 0) return;
        try
        {
            var p = Process.GetProcessById(pid);
            if (Protected.Contains(p.ProcessName)) return;
            p.CloseMainWindow();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            t.Tick += (_, _) => { t.Stop(); try { if (!p.HasExited) p.Kill(true); } catch { } GameLibrary.Running = null; };
            t.Start();
        }
        catch (Exception e) { AppLog.Write("overlay close game: " + e.Message); }
    }
}

class OverlayWindow : Window
{
    class Item { public string Glyph = "", Label = ""; public Action Act = () => { }; public Border Box = new(); public TextBlock Text = new(); public bool Confirm; }
    readonly List<Item> items = new();
    int sel;
    bool confirmClose;
    readonly Item volume, mouse, closeGame, focus;
    readonly TextBlock desc = Ui.Text("", 16, false, "#D6E4F7");

    public OverlayWindow(PixelPoint pos, double w, double h, bool hasGame)
    {
        SystemDecorations = SystemDecorations.None;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = pos; Width = w; Height = h;

        Item Add(string glyph, string label, Action act) { var it = new Item { Glyph = glyph, Label = label, Act = act }; items.Add(it); return it; }
        Add("", "Resume", Overlay.Resume);
        Add("", "Home", Overlay.Home);
        Add("", "Switch", Overlay.Switch);
        volume = Add("", "Volume", () => Overlay.VolumeKey(0));
        Add("", "Wi-Fi", Overlay.WiFi);
        mouse = Add("", "Mouse", () => { PcTools.ToggleMouse(); RefreshLabels(); });
        focus = Add("\uE72E", "Focus", () => { Overlay.ToggleFocus?.Invoke(); RefreshLabels(); });
        Add("", "Settings", Overlay.Settings);
        closeGame = Add("", "Close game", () =>
        {
            if (!Overlay.HasGame) return;
            if (!confirmClose) { confirmClose = true; RefreshLabels(); return; }
            Overlay.CloseGame();
        });
        if (!hasGame) items.Remove(closeGame);

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        bar.Children.Add(new Border { Width = 46, Height = 46, Margin = new Thickness(0, 0, 8, 0), Child = GameRowStyle.Mark() });
        foreach (var it in items)
        {
            var g = new TextBlock { Text = it.Glyph, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 24, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center };
            it.Text = Ui.Text(it.Label, 12, false, "#CFD8E6"); it.Text.HorizontalAlignment = HorizontalAlignment.Center;
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 }; col.Children.Add(g); col.Children.Add(it.Text);
            it.Box = new Border { Width = 84, Height = 64, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(3), BorderBrush = Brushes.Transparent, Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            var item = it;
            it.Box.PointerPressed += (_, e) => { sel = items.IndexOf(item); Paint(); item.Act(); e.Handled = true; };
            bar.Children.Add(it.Box);
        }
        var clock = Ui.Clock(); clock.FontSize = 28; clock.Margin = new Thickness(16, 0, 8, 0); clock.VerticalAlignment = VerticalAlignment.Center;
        bar.Children.Add(DevicesChip.Chip(false));
        bar.Children.Add(clock);

        var panel = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 26, 0, 0),
            Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(16), Background = Ui.B("#F5141A24"), BorderBrush = Ui.B("#33FFFFFF"), BorderThickness = new Thickness(1), Child = bar,
            BoxShadow = BoxShadows.Parse("0 8 30 0 #AA000000"),
        };
        var note = Ui.Text("◀ ▶ move   ·   A choose   ·   B resume   ·   Guide button closes", 16, false, "#B9CDEA");
        note.HorizontalAlignment = HorizontalAlignment.Center; note.VerticalAlignment = VerticalAlignment.Top; note.Margin = new Thickness(0, 120, 0, 0);
        var root = new Grid { Background = Ui.B("#99000000") };
        desc.HorizontalAlignment = HorizontalAlignment.Center; desc.VerticalAlignment = VerticalAlignment.Top; desc.Margin = new Thickness(0, 156, 0, 0); desc.MaxWidth = 760; desc.TextWrapping = TextWrapping.Wrap; desc.TextAlignment = TextAlignment.Center;
        root.Children.Add(panel); root.Children.Add(note); root.Children.Add(desc);
        Content = root;
        KeyDown += (_, e) => { if (OnKey(e.Key)) e.Handled = true; };
        RefreshLabels(); Paint();
    }

    void RefreshLabels()
    {
        mouse.Text.Text = PcTools.MouseOn ? "Mouse: on" : "Mouse: off";
        bool locked = Overlay.FocusLocked?.Invoke() ?? false;
        focus.Text.Text = locked ? "Focus: locked" : "Focus: free";
        desc.Text = items[sel] == focus ? (locked ? "LOCKED: Mega Hub + takes the controller back if focus falls to the desktop, so you never need a mouse click. Press A to unlock." : "FREE: Mega Hub + stays wherever you click, and the controller only works while it is in front. Press A to lock.") : "";
        closeGame.Text.Text = confirmClose ? "Press A again" : "Close game";
    }

    void Paint()
    {
        for (int i = 0; i < items.Count; i++)
        {
            bool on = i == sel;
            items[i].Box.Background = on ? Ui.B("#2A2F3A") : Brushes.Transparent;
            items[i].Box.BorderBrush = on ? Brushes.White : Brushes.Transparent;
        }
    }

    // keys (from the keyboard or the controller) while the bar is open; everything is swallowed so nothing behind reacts
    public bool OnKey(Key k)
    {
        if (k == Key.Left) { sel = Math.Max(0, sel - 1); confirmClose = false; }
        else if (k == Key.Right) { sel = Math.Min(items.Count - 1, sel + 1); confirmClose = false; }
        else if (k == Key.Up && items[sel] == volume) Overlay.VolumeKey(1);
        else if (k == Key.Down && items[sel] == volume) Overlay.VolumeKey(-1);
        else if (k == Key.Enter || k == Key.Space) { items[sel].Act(); if (Overlay.IsOpen) { RefreshLabels(); Paint(); } return true; }
        else if (k == Key.Escape || k == Key.Back) { Overlay.Close(); return true; }
        RefreshLabels(); Paint();
        return true;
    }
}
