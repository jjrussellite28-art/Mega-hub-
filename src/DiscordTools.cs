using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MegaHubPlus;

// Discord stays Discord. Mega Hub + only starts it, switches to it and back, and presses the two shortcuts you set inside Discord.
// In Discord: Settings > Keybinds > add "Toggle Mute" = Ctrl+Shift+M and "Toggle Deafen" = Ctrl+Shift+D (tick the global option).
public static class DiscordTools
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    static IntPtr gameWindow;

    public static string? Exe()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var update = Path.Combine(local, "Discord", "Update.exe");
        return File.Exists(update) ? update : null;
    }

    public static bool Installed => Exe() != null;

    static IntPtr WindowOf(string name) => Process.GetProcessesByName(name).Select(p => p.MainWindowHandle).FirstOrDefault(h => h != IntPtr.Zero);

    // remembers the game window so "Back to game" can return to it
    public static void RememberGame(Game g)
    {
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try { var f = p.MainModule?.FileName; if (f != null && !string.IsNullOrEmpty(g.Folder) && f.StartsWith(g.Folder, StringComparison.OrdinalIgnoreCase) && p.MainWindowHandle != IntPtr.Zero) { gameWindow = p.MainWindowHandle; return; } } catch { }
            }
        }
        catch { }
    }

    public static bool Open()
    {
        try
        {
            var h = WindowOf("Discord");
            if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); return true; }
            var exe = Exe(); if (exe == null) return false;
            Process.Start(new ProcessStartInfo(exe, "--processStart Discord.exe") { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) { AppLog.Write("discord open: " + ex.Message); return false; }
    }

    public static bool BackToGame()
    {
        if (gameWindow == IntPtr.Zero) return false;
        ShowWindow(gameWindow, 9); return SetForegroundWindow(gameWindow);
    }

    // Ctrl+Shift+<key>
    static void Combo(byte key)
    {
        keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(0x10, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, 0, UIntPtr.Zero); keybd_event(key, 0, 2, UIntPtr.Zero);
        keybd_event(0x10, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero);
    }

    public static void ToggleMute() => Combo(0x4D);     // M
    public static void ToggleDeafen() => Combo(0x44);   // D
}
