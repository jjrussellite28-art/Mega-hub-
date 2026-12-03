using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace MegaHubPlus;

// Remote play (PC to phone / TV) uses Sunshine, a free GPL-3.0 streaming server by LizardByte (github.com/LizardByte/Sunshine).
// Mega Hub + finds it, installs it and keeps it up to date with one button. Nothing is sent anywhere except the download from GitHub.
public static class RemotePlay
{
    const string Repo = "LizardByte/Sunshine";
    static readonly HttpClient http = Make();
    static HttpClient Make() { var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus"); return h; }

    static string? ExePath()
    {
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            if (string.IsNullOrEmpty(root)) continue;
            var p = Path.Combine(root, "Sunshine", "sunshine.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public static bool Installed => ExePath() != null;

    public static string Version()
    {
        try { var p = ExePath(); return p == null ? "" : FileVersionInfo.GetVersionInfo(p).ProductVersion ?? ""; } catch { return ""; }
    }

    public static bool UpdateAvailable, AskNow;
    public static Action? OnPrompt;   // MainWindow opens the Yes / No question

    public static string StatusText() => Installed ? "Installed" + (Version() is { Length: > 0 } v ? " " + v : "") + (UpdateAvailable ? " - update available" : "") : "Not installed";

    // asks GitHub once when Mega Hub + starts; if Sunshine is installed and a newer one exists, a notice goes on the bell
    public static async void CheckForUpdate()
    {
        try
        {
            if (!Installed || Version().Length == 0) return;
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/latest"));
            var tag = (doc.RootElement.GetProperty("tag_name").GetString() ?? "").TrimStart('v');
            var mine = Version().Split('+')[0].TrimStart('v');
            if (tag.Length == 0 || tag.StartsWith(mine, StringComparison.OrdinalIgnoreCase) || mine.StartsWith(tag, StringComparison.OrdinalIgnoreCase)) return;
            UpdateAvailable = true;
            Avalonia.Threading.Dispatcher.UIThread.Post(() => Notices.Add("Sunshine update available", "Version " + tag + " is out. Settings > Phone > Remote play > Streaming server > Update Sunshine."));
            AskNow = true; Avalonia.Threading.Dispatcher.UIThread.Post(() => OnPrompt?.Invoke());
        }
        catch { }
    }

    // downloads the newest installer from the official Sunshine page and starts it; Windows then asks you to press Yes (only you can)
    public static async Task<string> InstallOrUpdate()
    {
        try
        {
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/latest"));
            var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            string? url = null, name = null;
            // Sunshine now ships a Windows .msi installer (it used to be an .exe); pick the one for this PC
            string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "ARM64" : "AMD64";
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
            {
                var n = a.GetProperty("name").GetString() ?? "";
                if (n.Contains("windows", StringComparison.OrdinalIgnoreCase) && n.Contains(arch, StringComparison.OrdinalIgnoreCase) && n.Contains("installer", StringComparison.OrdinalIgnoreCase)
                    && (n.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
                { url = a.GetProperty("browser_download_url").GetString(); name = n; if (n.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)) break; }
            }
            if (url == null || name == null) return "Could not find the Sunshine installer on its page.";
            if (Installed && Version().Length > 0 && tag.TrimStart('v').StartsWith(Version().Split('+')[0], StringComparison.OrdinalIgnoreCase))
                return "Sunshine is already up to date (" + tag + ").";
            var dir = Path.Combine(Path.GetTempPath(), "MegaHubPlus"); Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, name);
            using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                await using var fs = File.Create(file);
                await resp.Content.CopyToAsync(fs);
            }
            if (file.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo("msiexec.exe", "/i \"" + file + "\"") { UseShellExecute = true });
            else Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            return "Sunshine " + tag + " installer is open. Press Yes when Windows asks.";
        }
        catch (Exception ex) { AppLog.Write("sunshine: " + ex.Message); return "Could not get Sunshine: " + ex.Message; }
    }

    // Sunshine's own page (on this PC only) where a phone's pairing PIN is typed in
    public static void OpenPairPage()
    {
        try { Process.Start(new ProcessStartInfo("https://localhost:47990/pin") { UseShellExecute = true }); } catch { }
    }
}
