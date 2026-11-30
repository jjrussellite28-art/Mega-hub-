using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace MegaHubPlus;

// The way out, always: Ctrl + Alt + F12 switches between Mega Hub + and the Windows desktop, from any program.
public static class Hatch
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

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
                    if (killHeld > 18) Environment.Exit(0);   // held about 1.5 seconds
                }
                catch { }
                Thread.Sleep(80);
            }
        }) { IsBackground = true };
        t.Start();
    }
}
