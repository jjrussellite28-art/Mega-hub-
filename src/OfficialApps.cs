using System.Diagnostics;

namespace MegaHubPlus;

// Official streaming apps from the Microsoft Store. Mega Hub + only opens them (or opens their Store page); you need your own subscription.
public static class OfficialApps
{
    public static readonly (string name, string query)[] List =
    {
        ("Netflix", "Netflix"), ("Disney+", "Disney+"), ("Prime Video", "Prime Video"), ("Max", "Max"),
        ("Hulu", "Hulu"), ("Paramount+", "Paramount+"), ("Apple TV", "Apple TV"), ("Peacock", "Peacock"),
    };

    // every app that is in the Start menu: name and id (read by Windows itself, nothing is guessed)
    public static async Task<Dictionary<string, string>> Installed()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-StartApps | ForEach-Object { $_.Name + '|' + $_.AppID }\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi);
            if (p == null) return d;
            var text = await p.StandardOutput.ReadToEndAsync();
            foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var i = line.IndexOf('|'); if (i <= 0) continue;
                d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
        }
        catch (Exception ex) { AppLog.Write("official apps: " + ex.Message); }
        return d;
    }

    public static string? Find(Dictionary<string, string> all, string name)
    {
        foreach (var kv in all) if (kv.Key.Equals(name, StringComparison.OrdinalIgnoreCase) || kv.Key.StartsWith(name, StringComparison.OrdinalIgnoreCase)) return kv.Value;
        return null;
    }

    public static void Launch(string appId) { try { Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + appId) { UseShellExecute = true }); } catch { } }
    public static void OpenStore(string query) { try { Process.Start(new ProcessStartInfo("ms-windows-store://search/?query=" + Uri.EscapeDataString(query)) { UseShellExecute = true }); } catch { } }
}
