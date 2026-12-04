using System.Runtime.InteropServices;
using Avalonia.Input;
using Avalonia.Threading;

namespace MegaHubPlus;

// Reads an Xbox-style controller (XInput) and turns it into key presses.
// D-pad / left stick = arrows, A = Enter, B = Escape, Start = S (Settings).
public class Gamepad
{
    [StructLayout(LayoutKind.Sequential)]
    struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }

    [DllImport("xinput1_4.dll")]
    static extern int XInputGetState(int user, out XState state);

    // while the overlay is open it takes every key; the rest of the app and anything behind gets nothing
    public static Func<Key, bool>? Intercept;
    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    static extern int XInputGetStateEx(int user, out XState state);   // the same as XInputGetState, plus the Guide button
    static bool exFailed;
    static int GetState(int i, out XState s)
    {
        if (!exFailed) { try { return XInputGetStateEx(i, out s); } catch { exFailed = true; } }
        return XInputGetState(i, out s);
    }
    bool guideWas, overlayCombo;
    DateTime? overlayComboSince;

    readonly Action<Key> press;
    readonly Action? emergencyQuit;
    DateTime? comboSince;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    ushort prev;
    int stickDir; // 1 left, 2 right, 3 up, 4 down, 0 none
    Key? dpadHeld; DateTime dpadNext;
    DateTime nextRepeat;

    // what the pad is doing right now (for the button test screen)
    public static ushort LiveButtons;
    public static byte LiveLT, LiveRT;
    public static short LiveLX, LiveLY, LiveRX, LiveRY;

    public static bool IsConnected;
    public bool Connected { get => c; private set { c = value; IsConnected = value; } }
    bool c;
    public string Kind { get => k; private set { k = value; PadKind = value; } }
    string k = "Xbox";
    public static string PadKind = "Xbox";
    public string Preset { get; private set; } = "Xbox-Series";
    readonly SdlPad sdlPad = new();
    int slot = -1;
    DateTime nextBat;

    public Gamepad(Action<Key> press, Action? emergencyQuit = null)
    {
        this.press = k => { if (Intercept != null && Intercept(k)) return; press(k); };
        this.emergencyQuit = emergencyQuit;
        timer.Tick += (_, _) => Poll();
        timer.Start();
        // keeps the live pad values fresh on its own thread, so the controller mouse still sees the trigger let go
        // while Windows is busy inside a title-bar button press (the UI thread is stuck in that loop and its timers stop)
        if (!liveStarted)
        {
            liveStarted = true;
            var t = new System.Threading.Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        int sl = slot;
                        if (sl >= 0 && Kind == "Xbox" && GetState(sl, out var s) == 0)
                        { LiveButtons = s.Buttons; LiveLT = s.LT; LiveRT = s.RT; LiveLX = s.LX; LiveLY = s.LY; LiveRX = s.RX; LiveRY = s.RY; }
                    }
                    catch { }
                    System.Threading.Thread.Sleep(8);
                }
            }) { IsBackground = true, Name = "pad-live" };
            t.Start();
        }
    }
    static bool liveStarted;

    DateTime nextScan;

    void Poll()
    {
        PollBattery();
        PollInner();
    }

    void PollBattery()
    {
        if (DateTime.UtcNow < nextBat) return;
        nextBat = DateTime.UtcNow.AddSeconds(2);
        PadBattery.Tick(Connected, Kind, Kind == "Xbox" ? slot : -1, Kind == "Xbox" ? -1 : sdlPad.PowerLevel());
    }

    void PollInner()
    {
        // not connected: look again only once a second (checking empty slots every tick is slow)
        if (!Connected && DateTime.UtcNow < nextScan) return;
        try
        {
            XState s;
            // a PlayStation / Nintendo pad that is already in use is read first
            if (Connected && Kind != "Xbox" && sdlPad.TryRead(out var b0, out var lx0)) { Handle(new XState { Buttons = b0, LX = lx0 }); return; }
            for (int i = 0; i < 4; i++)
                if (GetState(i, out s) == 0) { slot = i; Connected = true; Kind = "Xbox"; Preset = "Xbox-Series"; Handle(s); return; }
            if (sdlPad.TryRead(out var b, out var lx)) { slot = -1; Connected = true; Kind = sdlPad.Kind; Preset = sdlPad.Preset; Handle(new XState { Buttons = b, LX = lx }); return; }
        }
        catch (Exception ex) { AppLog.Write("controller read: " + ex.Message); }
        // nothing found (unplugged or never plugged): forget old button/stick state so nothing sticks
        if (Connected) AppLog.Write("controller disconnected");
        Connected = false;
        prev = 0; stickDir = 0; comboSince = null;
        nextScan = DateTime.UtcNow.AddSeconds(1);
    }

    void Handle(XState s)
    {
        ushort b = s.Buttons;
        LiveButtons = b; LiveLT = s.LT; LiveRT = s.RT; LiveLX = s.LX; LiveLY = s.LY; LiveRX = s.RX; LiveRY = s.RY;
        // the overlay: the Guide button, or LB + RB + Start held for a second while you are in another program
        bool guide = (b & 0x0400) != 0;
        if (guide && !guideWas) Overlay.Toggle();
        guideWas = guide;
        if ((b & 0x0310) == 0x0310 && !Overlay.IsOpen && !Overlay.OurInFront())
        {
            overlayComboSince ??= DateTime.UtcNow;
            if (!overlayCombo && DateTime.UtcNow - overlayComboSince.Value > TimeSpan.FromSeconds(1)) { overlayCombo = true; Overlay.Toggle(); }
        }
        else if ((b & 0x0310) != 0x0310) { overlayComboSince = null; overlayCombo = false; }
        // emergency exit: hold Back + Start for 3 seconds
        if ((b & 0x0030) == 0x0030)
        {
            comboSince ??= DateTime.UtcNow;
            if (DateTime.UtcNow - comboSince.Value > TimeSpan.FromSeconds(3)) emergencyQuit?.Invoke();
        }
        else comboSince = null;
        ushort down = (ushort)(b & ~prev);
        prev = b;
        // Pad mouse mode: the pad is only a mouse and a keyboard for Windows. Mega Hub + does not use it as a controller (no A / B / D-pad selecting), only the mouse hover and click count.
        if (PcTools.MouseOn || PadKeyboard.Active) { dpadHeld = null; stickDir = 0; return; }
        if ((down & 0x0004) != 0) press(Key.Left);   // dpad left
        if ((down & 0x0008) != 0) press(Key.Right);  // dpad right
        if ((down & 0x0001) != 0) press(Key.Up);
        if ((down & 0x0002) != 0) press(Key.Down);
        if ((down & 0x1000) != 0) press(Key.Enter);  // A
        if ((down & 0x2000) != 0) press(Key.Escape); // B
        if ((down & 0x0010) != 0) press(Key.S);      // Start
        if ((down & 0x8000) != 0) press(Key.Y);      // Y
        if ((down & 0x4000) != 0) press(Key.X);      // X: Apps
        if ((down & 0x0020) != 0 && (b & 0x0010) == 0) press(Key.F7);   // View: Notifications (not when held with Menu for the emergency exit)
        if ((down & 0x0100) != 0) press(Key.PageUp);   // LB: previous tab
        if ((down & 0x0200) != 0) press(Key.PageDown); // RB: next tab

        // hold a D-pad direction: it keeps going (first repeat after 0.35 s, then fast), like a keyboard
        Key? held = (b & 0x0001) != 0 ? Key.Up : (b & 0x0002) != 0 ? Key.Down : (b & 0x0004) != 0 ? Key.Left : (b & 0x0008) != 0 ? Key.Right : null;
        if (held == null) dpadHeld = null;
        else if (held != dpadHeld || (down & 0x000F) != 0) { dpadHeld = held; dpadNext = DateTime.UtcNow.AddMilliseconds(350); }
        else if (DateTime.UtcNow >= dpadNext) { dpadNext = DateTime.UtcNow.AddMilliseconds(90); press(held.Value); }

        // while the stick is moving the mouse pointer it must not also press Left/Right (that made a sound and moved things on the page)
        if (PcTools.MouseOn) { stickDir = 0; return; }
        // left stick = arrows in all four directions (the stronger direction wins, so a diagonal wobble does not fire the wrong key)
        int ax = Math.Abs((int)s.LX), ay = Math.Abs((int)s.LY);
        int dir = Math.Max(ax, ay) < 16000 ? 0 : ax >= ay ? (s.LX < 0 ? 1 : 2) : (s.LY > 0 ? 3 : 4);
        if (dir == 0) { stickDir = 0; return; }
        var key = dir == 1 ? Key.Left : dir == 2 ? Key.Right : dir == 3 ? Key.Up : Key.Down;
        var now = DateTime.UtcNow;
        if (dir != stickDir) { stickDir = dir; nextRepeat = now.AddMilliseconds(350); press(key); }
        else if (now >= nextRepeat) { nextRepeat = now.AddMilliseconds(130); press(key); }
    }
}
