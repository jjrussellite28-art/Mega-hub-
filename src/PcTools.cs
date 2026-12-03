using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace MegaHubPlus;

// Extras from the old MegaHub: controller as mouse, Windows Security quick scan.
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
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    static bool yWas;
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
        Say?.Invoke(MouseOn ? "Controller mouse ON (left stick moves, right trigger = click, left trigger = right-click, hold LB = slow, right stick scrolls, Y closes the window in front). Click both sticks to turn off." : "Controller mouse OFF");
    }

    static double Curve(short v)
    {
        double x = v / 32768.0;
        if (Math.Abs(x) < 0.28) return 0;   // bigger dead zone so a drifting stick does not move the pointer
        x = (Math.Abs(x) - 0.28) / 0.72;
        return Math.Sign(v) * x * x;
    }

    // round dead zone on the whole stick (not per direction), and a stick pushed mostly sideways moves only sideways
    static void Stick(out double x, out double y)
    {
        double lx = Gamepad.LiveLX / 32768.0, ly = -Gamepad.LiveLY / 32768.0;
        double mag = Math.Sqrt(lx * lx + ly * ly);
        x = y = 0;
        if (mag < 0.28) return;
        double speed = Math.Min(1, (mag - 0.28) / 0.72); speed *= speed;
        double nx = lx / mag, ny = ly / mag;
        if (Math.Abs(nx) > 2.4 * Math.Abs(ny)) ny = 0;
        else if (Math.Abs(ny) > 2.4 * Math.Abs(nx)) nx = 0;
        x = nx * speed; y = ny * speed;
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
            if (!MouseOn) { ReleasePointer(); return; }
            // inside Mega Hub + the pointer stays on its screen; over a Windows prompt or another program it moves freely, so you can click Allow with the pad
            if (OurWindowInFront()) LockPointer(); else ReleasePointer();
            Stick(out double x, out double y);
            if (x != 0 || y != 0)
            {
                // relative moves (like a real mouse) with the leftover fraction kept, so nothing is read back from Windows and nothing drifts
                double k = (b & 0x0100) != 0 ? 0.25 : 1.0;   // hold the left bumper = slow, precise pointer for small buttons
                px += x * 22 * k; py += y * 22 * k;
                int dx = (int)Math.Truncate(px), dy = (int)Math.Truncate(py);
                px -= dx; py -= dy;
                if (dx != 0 || dy != 0) mouse_event(0x0001, dx, dy, 0, UIntPtr.Zero);
            }
            else { px = 0; py = 0; }
            bool a = (b & 0x1000) != 0 || Gamepad.LiveRT > 100, r = (b & 0x2000) != 0 || Gamepad.LiveLT > 100;   // triggers are the mouse buttons: right trigger = left click, left trigger = right click (A and B work too)
            if (a != aWas) mouse_event(a ? 0x2u : 0x4u, 0, 0, 0, UIntPtr.Zero);
            if (RightClick && r != bWas) mouse_event(r ? 0x8u : 0x10u, 0, 0, 0, UIntPtr.Zero);
            aWas = a; bWas = r;
            // Y closes the window in front (Alt+F4) when it is another program, so you never have to hit its small X; never inside Mega Hub +
            bool yb = (b & 0x8000) != 0;
            if (yb && !yWas && !OurWindowInFront()) { keybd_event(0x12, 0, 0, UIntPtr.Zero); keybd_event(0x73, 0, 0, UIntPtr.Zero); keybd_event(0x73, 0, 2, UIntPtr.Zero); keybd_event(0x12, 0, 2, UIntPtr.Zero); }
            yWas = yb;
            if (++ticks % 3 == 0)
            {
                double sy = Curve(Gamepad.LiveRY);
                if (sy != 0) mouse_event(0x0800, 0, 0, (int)Math.Round(sy * 120), UIntPtr.Zero);
            }
        }
        catch { }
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
