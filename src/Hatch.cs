using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace MegaHubPlus;

// The way out, always: Ctrl + Alt + F12 switches between Mega Hub + and the Windows desktop, from any program.
public static class Hatch
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

    public static void Start(Action toggle)
    {
        if (!OperatingSystem.IsWindows()) return;
        var t = new Thread(() =>
        {
            bool was = false;
            while (true)
            {
                try
                {
                    bool down = (GetAsyncKeyState(0x11) & 0x8000) != 0 && (GetAsyncKeyState(0x12) & 0x8000) != 0 && (GetAsyncKeyState(0x7B) & 0x8000) != 0;
                    if (down && !was) Dispatcher.UIThread.Post(toggle);
                    was = down;
                }
                catch { }
                Thread.Sleep(80);
            }
        }) { IsBackground = true };
        t.Start();
    }
}
