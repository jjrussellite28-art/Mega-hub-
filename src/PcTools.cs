using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace MegaHubPlus;

// Extras from the old MegaHub: controller as mouse, NordVPN on/off, Windows Security quick scan.
public static class PcTools
{
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ClipCursor(ref RECT r);
    [DllImport("user32.dll")] static extern bool ClipCursor(IntPtr r);
    static bool clipped;

    // keeps the pointer inside the Mega Hub + window (so it cannot wander onto the second monitor)
    static void LockPointer()
    {
        try { if (GetWindowRect(GetForegroundWindow(), out var r)) { ClipCursor(ref r); clipped = true; } } catch { }
    }
    // when the controller mouse is switched on, the pointer jumps to the middle of the Mega Hub + window so you can see it
    static void CenterPointer()
    {
        try { var h = GetForegroundWindow(); if (OurWindowInFront() && GetWindowRect(h, out var r)) SetCursorPos((r.L + r.R) / 2, (r.T + r.B) / 2); } catch { }
    }
    public static void ReleasePointer()
    {
        if (!clipped) return;
        try { ClipCursor(IntPtr.Zero); } catch { }
        clipped = false;
    }

    // the pointer is only moved while Mega Hub + is the window in front (never from the background)
    static bool OurWindowInFront()
    {
        try { GetWindowThreadProcessId(GetForegroundWindow(), out var pid); return pid == (uint)Environment.ProcessId; } catch { return false; }
    }
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);

    public static bool MouseOn { get; private set; }
    public static bool RightClick = true;
    public static Action<string>? Say;
    static DispatcherTimer? timer;
    static bool comboWas, aWas, bWas;
    static int ticks, lastX, lastY;
    static double px, py;
    static bool havePos;

    // starts watching for Left stick click + Right stick click together (toggles the mouse), from any program
    public static void Start()
    {
        if (!OperatingSystem.IsWindows()) return;
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    public static void ToggleMouse()
    {
        MouseOn = !MouseOn; havePos = false;
        if (!MouseOn) ReleasePointer(); else CenterPointer();
        if (!RightClick) return;   // inside the browser: no message
        Say?.Invoke(MouseOn ? "Controller mouse ON (left stick moves, right stick scrolls, A click, B right-click). Click both sticks to turn off." : "Controller mouse OFF");
    }

    static double Curve(short v)
    {
        double x = v / 32768.0;
        if (Math.Abs(x) < 0.28) return 0;   // bigger dead zone so a drifting stick does not move the pointer
        x = (Math.Abs(x) - 0.28) / 0.72;
        return Math.Sign(v) * x * x;
    }

    static void Tick()
    {
        try
        {
            var b = Gamepad.LiveButtons;
            bool combo = (b & 0x0040) != 0 && (b & 0x0080) != 0;
            if (combo && !comboWas) ToggleMouse();
            comboWas = combo;
            if (Overlay.IsOpen) { ReleasePointer(); return; }
            if (!MouseOn || !OurWindowInFront()) { ReleasePointer(); return; }
            LockPointer();
            double x = Curve(Gamepad.LiveLX), y = Curve((short)-Gamepad.LiveLY);
            if ((x != 0 || y != 0) && GetCursorPos(out var p))
            {
                // keep our own exact position; reading the pointer back every tick lost a pixel on scaled screens and pulled it one way
                if (!havePos || Math.Abs(p.X - lastX) > 3 || Math.Abs(p.Y - lastY) > 3) { px = p.X; py = p.Y; }
                px += x * 24; py += y * 24;
                lastX = (int)Math.Round(px); lastY = (int)Math.Round(py);
                SetCursorPos(lastX, lastY); havePos = true;
            }
            bool a = (b & 0x1000) != 0, r = (b & 0x2000) != 0;
            if (a != aWas) mouse_event(a ? 0x2u : 0x4u, 0, 0, 0, UIntPtr.Zero);
            if (RightClick && r != bWas) mouse_event(r ? 0x8u : 0x10u, 0, 0, 0, UIntPtr.Zero);
            aWas = a; bWas = r;
            if (++ticks % 3 == 0)
            {
                double sy = Curve(Gamepad.LiveRY);
                if (sy != 0) mouse_event(0x0800, 0, 0, (int)Math.Round(sy * 120), UIntPtr.Zero);
            }
        }
        catch { }
    }

    // ---- NordVPN (you sign in inside the NordVPN app once; Mega Hub + never sees account details)
    public static string? NordExe()
    {
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            var p = Path.Combine(root, "NordVPN", "NordVPN.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public static string Vpn(bool connect)
    {
        var exe = NordExe();
        if (exe == null) return "NordVPN is not installed on this PC.";
        try { Process.Start(new ProcessStartInfo(exe, connect ? "-c" : "-d") { UseShellExecute = true }); return connect ? "Connecting NordVPN..." : "Disconnecting NordVPN..."; }
        catch (Exception ex) { return "Could not start NordVPN: " + ex.Message; }
    }

    // ---- Windows Security quick scan (Microsoft Defender)
    public static string QuickScan()
    {
        try
        {
            Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"Start-MpScan -ScanType QuickScan\"") { UseShellExecute = false, CreateNoWindow = true });
            return "Quick scan started in the background. Windows Security will tell you if it finds something.";
        }
        catch (Exception ex) { return "Could not start the scan: " + ex.Message; }
    }
}
