using System.Diagnostics;

namespace MegaHubPlus;

// Optional: stops Windows turning the pad into arrow keys for its own apps (that is what draws the white box around buttons in Windows Settings).
// It changes one Windows value, needs one admin prompt, and is undone from Settings or automatically when Mega Hub + is uninstalled.
public static class GamepadBorder
{
    const string Key = @"HKLM\SOFTWARE\Microsoft\Input\Settings\ControllerProcessor\ControllerToVKMapping";
    static string Flag => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "border-fix.flag");

    // true while the value is set to 0
    public static bool IsOn()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            var psi = new ProcessStartInfo("reg.exe", "query \"" + Key + "\" /v Enabled") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using var p = Process.Start(psi)!; var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(4000);
            return o.Contains("0x0");
        }
        catch { return false; }
    }

    // returns a short message for the screen. Shows the normal Windows admin prompt.
    public static string Set(bool on)
    {
        if (!OperatingSystem.IsWindows()) return "Only on Windows.";
        try
        {
            var args = on ? "add \"" + Key + "\" /v Enabled /t REG_DWORD /d 0 /f" : "delete \"" + Key + "\" /v Enabled /f";
            var psi = new ProcessStartInfo("reg.exe", args) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
            using var p = Process.Start(psi); p?.WaitForExit(15000);
        }
        catch { return "Not changed (the Windows admin prompt was cancelled)."; }
        bool now = IsOn();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Flag)!);
            if (now) File.WriteAllText(Flag, "on"); else if (File.Exists(Flag)) File.Delete(Flag);
        }
        catch { }
        if (on) return now ? "Done. Windows should stop drawing the white box. If you still see it, turn this Off again: it does not work on every Windows version." : "Windows did not accept the change on this version, so nothing was changed.";
        return now ? "Could not switch it off. Try again." : "Back to normal Windows behaviour.";
    }
}
