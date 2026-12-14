using System.Diagnostics;

namespace MegaHubPlus;

// Developer options: restart the app, or pull the newest code, rebuild and reopen it (for the quick local build on the developer's laptop).
public static class DevLoop
{
    static string Repo => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "mega-hub-plus");
    static string Script => Path.Combine(Repo, "tools", "rebuild.cmd");

    // true only on a laptop that has the quick-build folder (the mega-hub-plus folder in the user folder)
    public static bool Available => Directory.Exists(Path.Combine(Repo, ".git")) && File.Exists(Script);

    public static string? GetNewest()
    {
        if (!Available) return "The quick-build folder was not found. It should be the mega-hub-plus folder in your user folder.";
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", "/c start \"Mega Hub quick build\" \"" + Script + "\"") { UseShellExecute = false, CreateNoWindow = true });
        }
        catch (Exception ex) { return "Could not start it: " + ex.Message; }
        ShellControl.SkipRestore = true;
        Environment.Exit(0);
        return null;
    }

    public static string? Restart()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return "Could not find the program to restart.";
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false });
        }
        catch (Exception ex) { return "Could not restart: " + ex.Message; }
        ShellControl.SkipRestore = true;
        Environment.Exit(0);
        return null;
    }
}
