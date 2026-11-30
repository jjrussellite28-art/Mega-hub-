using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace MegaHubPlus;

// The way out, always: Ctrl + Alt + F12 switches between Mega Hub + and the Windows desktop, from any program.
public static class Hatch
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int XInputGetState(int user, out XState state);
    [StructLayout(LayoutKind.Sequential)] struct XPad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [StructLayout(LayoutKind.Sequential)] struct XState { public uint Packet; public XPad Pad; }
    // hold View + Menu (Back + Start) on an Xbox-style pad for about a second, from any program: opens the Home menu
    public static Action? PadHome;
    static int padHeld;
    static bool PadCombo()
    {
        try { for (int i = 0; i < 4; i++) if (XInputGetState(i, out var s) == 0 && (s.Pad.Buttons & 0x30) == 0x30) return true; }
        catch { }
        return false;
    }

    public static int Kill;   // which emergency keys (see KillNames)
    public static readonly string[] KillNames = { "Esc + F12", "Ctrl + Shift + F12", "Ctrl + Alt + Q", "Off" };
    static readonly (int a, int b)[] KillVk = { (0x1B, 0x7B), (0x11, 0x7B), (0x11, 0x51), (0, 0) };

    public static void Start(Action toggle)
    {
        if (!OperatingSystem.IsWindows()) return;
        var t = new Thread(() =>
        {
            bool was = false; int killHeld = 0;
            while (true)
            {
                try
                {
                    bool down = (GetAsyncKeyState(0x11) & 0x8000) != 0 && (GetAsyncKeyState(0x12) & 0x8000) != 0 && (GetAsyncKeyState(0x7B) & 0x8000) != 0;
                    if (down && !was) Dispatcher.UIThread.Post(toggle);
                    was = down;
                    var (ka, kb) = KillVk[Math.Clamp(Kill, 0, KillVk.Length - 1)];
                    bool kd = ka != 0 && (GetAsyncKeyState(ka) & 0x8000) != 0 && (GetAsyncKeyState(kb) & 0x8000) != 0 && (Kill != 1 || (GetAsyncKeyState(0x10) & 0x8000) != 0) && (Kill != 2 || (GetAsyncKeyState(0x12) & 0x8000) != 0);
                    killHeld = kd ? killHeld + 1 : 0;
                    padHeld = PadCombo() ? padHeld + 1 : 0;
                    if (padHeld == 13 && PadHome != null) Dispatcher.UIThread.Post(PadHome);
                    if (killHeld > 18) Environment.Exit(0);   // held about 1.5 seconds
                }
                catch { }
                Thread.Sleep(80);
            }
        }) { IsBackground = true };
        t.Start();
    }
}
