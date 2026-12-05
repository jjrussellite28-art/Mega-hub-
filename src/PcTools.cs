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

    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cb; public RECT mon, work; public uint flags; }
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    static RECT lastClip;

    // keeps the pointer inside the Mega Hub + window only when it fills a whole screen (couch / full-screen), so it cannot wander onto the second monitor.
    // A normal window is never fenced: the title bar buttons (minimize, maximize, close) need the pointer to move freely.
    static void LockPointer()
    {
        try
        {
            var h = GetForegroundWindow();
            if (!GetWindowRect(h, out var r)) return;
            var mi = new MONITORINFO { cb = Marshal.SizeOf<MONITORINFO>() };
            bool full = GetMonitorInfo(MonitorFromWindow(h, 2), ref mi) && r.R - r.L >= mi.mon.R - mi.mon.L - 16 && r.B - r.T >= mi.mon.B - mi.mon.T - 16;
            if (!full) { ReleasePointer(); return; }
            if (clipped && r.L == lastClip.L && r.T == lastClip.T && r.R == lastClip.R && r.B == lastClip.B) return;   // only when it changed
            ClipCursor(ref r); clipped = true; lastClip = r;
        }
        catch { }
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
    static bool yWas, pA, pB, pX, pU, pD, pL, pR, pS, pV;
    public static bool NextDouble, NextDrag, NextRight, Dragging;   // set by the pad keyboard: the next click is a double click / a click-and-hold
    public static void Tap(byte vk) { keybd_event(vk, 0, vk is >= 0x21 and <= 0x28 or 0x2D or 0x2E ? 1u : 0u, UIntPtr.Zero); keybd_event(vk, 0, (vk is >= 0x21 and <= 0x28 or 0x2D or 0x2E ? 1u : 0u) | 2u, UIntPtr.Zero); }
    public static void Combo(byte mod, byte vk) { keybd_event(mod, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); keybd_event(mod, 0, 2, UIntPtr.Zero); }
    public static void Hold(byte vk, bool down) => keybd_event(vk, 0, down ? 0u : 2u, UIntPtr.Zero);
    public static void Wheel(int clicks) => mouse_event(0x0800, 0, 0, clicks * 120, UIntPtr.Zero);
    [StructLayout(LayoutKind.Sequential)] struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public POINT pt; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO ci);
    [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr inst, int id);
    // the pointer is a text cursor (I-beam) = it is over a text box, a search bar or an address bar
    static bool OverTextBox()
    {
        try { var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() }; return GetCursorInfo(ref ci) && ci.hCursor != IntPtr.Zero && ci.hCursor == LoadCursor(IntPtr.Zero, 32513); }
        catch { return false; }
    }
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);

    public static bool MouseOn { get; private set; }
    public static bool RightClick = true;
    public static Action<string>? Say;
    public static AppSettings? Cfg;          // for the button map (Settings › Controller › Pad buttons)
    public static Action? OpenTutorial;      // the controls practice
    public static Action? OpenMapPage;       // opens that page
    static DispatcherTimer? timer;
    static bool comboWas, aWas, bWas;
    static int ticks, lastX, lastY;
    static double px, py;
    static bool havePos;

    // starts watching for Left stick click + Right stick click together (toggles the mouse), from any program
    public static void Start()
    {
        if (!OperatingSystem.IsWindows()) return;
        // its own thread (not the window's): while Windows tracks a title-bar button press the window's timers stop,
        // and the click's "let go" would never be sent, so the window looked frozen
        var th = new System.Threading.Thread(() =>
        {
            while (true) { Tick(); System.Threading.Thread.Sleep(16); }
        }) { IsBackground = true, Name = "pad-mouse" };
        th.Start();
    }

    public static void ToggleMouse()
    {
        MouseOn = !MouseOn; havePos = false;
        if (!MouseOn) ReleasePointer(); else CenterPointer();
        if (!RightClick) return;   // inside the browser: no message
        var say = Say; if (say == null) return;
        Dispatcher.UIThread.Post(() => say(MouseOn ? "Controller mouse ON (left stick moves, right trigger = click, left trigger = options bar, hold LB = slow, hold RB = fast, right stick scrolls, X keyboard, Y closes the window). Click both sticks to turn off." : "Controller mouse OFF"));
    }

    // one pad button's job (chosen in Settings › Controller › Pad buttons)
    static void Run(string id)
    {
        switch (id)
        {
            case "esc": Tap(0x1B); break;
            case "enter": Tap(0x0D); break;
            case "close": Combo(0x12, 0x73); break;
            case "win": Tap(0x5B); break;
            case "switch": Combo(0x12, 0x09); break;
            case "desktop": Combo(0x5B, 0x44); break;
            case "keyboard": Dispatcher.UIThread.Post(() => PadKeyboard.OpenKeyboard()); break;
            case "rightclick": mouse_event(0x8, 0, 0, 0, UIntPtr.Zero); mouse_event(0x10, 0, 0, 0, UIntPtr.Zero); break;
            case "backspace": Tap(0x08); break;
            case "space": Tap(0x20); break;
            case "tab": Tap(0x09); break;
        }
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
            PadKeyboard.Note(b, Gamepad.LiveRT);
            if (Overlay.IsOpen) { ReleasePointer(); return; }
            // the pad keyboard / options bar is open: the pad moves between its keys, the pointer stays still
            if (PadKeyboard.Active) { PadKeyboard.Pad(b, Gamepad.LiveLX, Gamepad.LiveLY); aWas = Gamepad.LiveRT > 100; bWas = Gamepad.LiveLT > 100; return; }
            if (!MouseOn) { ReleasePointer(); return; }
            // inside Mega Hub + the pointer stays on its screen; over a Windows prompt or another program it moves freely, so you can click Allow with the pad
            if (OurWindowInFront()) LockPointer(); else ReleasePointer();
            Stick(out double x, out double y);
            // the D-pad does what the left stick does: it moves the pointer (steady speed; LB slow, RB fast still apply)
            if (x == 0 && y == 0)
            {
                if ((b & 0x0004) != 0) x -= 0.45; if ((b & 0x0008) != 0) x += 0.45;
                if ((b & 0x0001) != 0) y -= 0.45; if ((b & 0x0002) != 0) y += 0.45;
            }
            if (x != 0 || y != 0)
            {
                // relative moves (like a real mouse) with the leftover fraction kept, so nothing is read back from Windows and nothing drifts
                double k = (b & 0x0100) != 0 ? 0.25 : (b & 0x0200) != 0 ? 2.2 : 1.0;   // hold the left bumper = slow, precise pointer for small buttons
                px += x * 22 * k; py += y * 22 * k;
                int dx = (int)Math.Truncate(px), dy = (int)Math.Truncate(py);
                px -= dx; py -= dy;
                if (dx != 0 || dy != 0) mouse_event(0x0001, dx, dy, 0, UIntPtr.Zero);
            }
            else { px = 0; py = 0; }
            bool a = Gamepad.LiveRT > 100, r = Gamepad.LiveLT > 100;   // triggers are the mouse buttons: right trigger = left click, left trigger = right click
            if (a != aWas)
            {
                if (a && NextDouble) { NextDouble = false; mouse_event(0x2, 0, 0, 0, UIntPtr.Zero); mouse_event(0x4, 0, 0, 0, UIntPtr.Zero); mouse_event(0x2, 0, 0, 0, UIntPtr.Zero); mouse_event(0x4, 0, 0, 0, UIntPtr.Zero); }
                else if (a && Dragging) { Dragging = false; mouse_event(0x4, 0, 0, 0, UIntPtr.Zero); }               // second click lets go
                else if (a && NextDrag) { NextDrag = false; Dragging = true; mouse_event(0x2, 0, 0, 0, UIntPtr.Zero); } // click and keep holding
                else if (!a && Dragging) { }                                                                         // keep holding after the trigger is released
                else if (a && NextRight) { NextRight = false; mouse_event(0x8, 0, 0, 0, UIntPtr.Zero); mouse_event(0x10, 0, 0, 0, UIntPtr.Zero); }   // "Right click" chosen in the options bar
                else mouse_event(a ? 0x2u : 0x4u, 0, 0, 0, UIntPtr.Zero);
            }
            if (r && !bWas) Dispatcher.UIThread.Post(() => PadKeyboard.OpenBar());   // left trigger = options bar
            aWas = a; bWas = r;
            // Away from Mega Hub + every other pad button has exactly one job (inside Mega Hub + they keep their normal jobs)
            if (!OurWindowInFront())
            {
                void Edge(ushort mask, ref bool was, Action act) { bool on = (b & mask) != 0; if (on && !was) act(); was = on; }
                // A only does something on a search box / address bar (the pointer is a text cursor): it clicks it and opens the keyboard
                Edge(0x1000, ref pA, () => { if (OverTextBox()) { mouse_event(0x2, 0, 0, 0, UIntPtr.Zero); mouse_event(0x4, 0, 0, 0, UIntPtr.Zero); Dispatcher.UIThread.Post(() => PadKeyboard.OpenKeyboard()); } });
                Edge(0x2000, ref pB, () => Run(PadActions.Get(Cfg, "B")));
                Edge(0x4000, ref pX, () => Run(PadActions.Get(Cfg, "X")));
                Edge(0x8000, ref yWas, () => Run(PadActions.Get(Cfg, "Y")));
                Edge(0x0010, ref pS, () => Run(PadActions.Get(Cfg, "Menu")));
                Edge(0x0020, ref pV, () => Run(PadActions.Get(Cfg, "View")));
            }
            else { pA = pB = pX = yWas = pU = pD = pL = pR = pS = pV = (b & 0xF03F) != 0; }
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
