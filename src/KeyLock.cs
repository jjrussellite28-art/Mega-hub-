using System.Runtime.InteropServices;

namespace MegaHubPlus;

// Couch mode only: blocks the keys that would take you out of Mega Hub + by accident (Windows key, Alt+Tab, Alt+Esc,
// Ctrl+Esc and Task Manager's Ctrl+Shift+Esc, Alt+F4, the Apps key). Ctrl+Alt+Del cannot be blocked by any program and is left alone.
// The emergency keys (Esc + F12, Ctrl + Shift + F12, Ctrl + Alt + Q, and Back + Start on the pad) are never blocked.
// Works only while Mega Hub + is the active window, and disappears by itself if the program ends.
public static class KeyLock
{
    delegate IntPtr Proc(int code, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct Kbd { public uint vk, scan, flags, time; public UIntPtr extra; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Proc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);

    static Proc? proc;
    static IntPtr hook;
    static Func<bool> active = () => false;
    public static bool Enabled = true;   // the Settings switch

    public static void Start(Func<bool> isActive)
    {
        if (!OperatingSystem.IsWindows() || hook != IntPtr.Zero) return;
        try
        {
            active = isActive;
            proc = Callback;
            hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) AppLog.Write("keylock: hook failed " + Marshal.GetLastWin32Error());
        }
        catch (Exception ex) { AppLog.Write("keylock: " + ex.Message); }
    }

    public static void Stop()
    {
        try { if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook); } catch { }
        hook = IntPtr.Zero;
    }

    static IntPtr Callback(int code, IntPtr w, IntPtr l)
    {
        try
        {
            if (code >= 0 && Enabled && active())
            {
                var k = Marshal.PtrToStructure<Kbd>(l);
                bool alt = (k.flags & 0x20) != 0;
                bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                uint v = k.vk;
                bool block = v == 0x5B || v == 0x5C || v == 0x5D               // Windows keys, Apps key
                          || (alt && (v == 0x09 || v == 0x1B || v == 0x73))   // Alt+Tab, Alt+Esc, Alt+F4
                          || (ctrl && v == 0x1B);                              // Ctrl+Esc, Ctrl+Shift+Esc
                if (block) return (IntPtr)1;
            }
        }
        catch { }
        return CallNextHookEx(hook, code, w, l);
    }
}
