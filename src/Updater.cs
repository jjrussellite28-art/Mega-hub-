using System.Diagnostics;
using System.Text.RegularExpressions;

namespace MegaHubPlus;

// Looks for a newer version when the app opens, and installs it.
// It checks the public Beta release.
public static class Updater
{
    public record Info(string Version, List<string> Notes);

    public const string Repo = "jjrussellite28-art/Mega-hub-";

    // The release text starts with "Version 0.1.N", then "What's new" lines that begin with "- ".
    public static async Task<Info?> CheckAsync(AppSettings s)
    {
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus-Updater");
            var json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/tags/Beta");
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var body = doc.RootElement.TryGetProperty("body", out var b) && b.ValueKind == System.Text.Json.JsonValueKind.String ? b.GetString() ?? "" : "";
            var m = Regex.Match(body, @"Version\s+(\d+\.\d+\.\d+)");
            if (!m.Success) return null;
            if (!Version.TryParse(m.Groups[1].Value, out var latest) || !Version.TryParse(BuildInfo.Version, out var mine)) return null;
            if (latest <= mine) return null;
            if (string.Equals(s.SkippedUpdate, m.Groups[1].Value, StringComparison.Ordinal)) return null;
            var notes = body.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("- ")).Select(l => l.Substring(2).Trim()).Where(l => l.Length > 0).Take(6).ToList();
            return new Info(m.Groups[1].Value, notes);
        }
        catch (Exception ex) { AppLog.Write("update check: " + ex.Message); return null; }
    }

    // Downloads the installer from the release, checks it, runs it quietly and closes this app so it can be replaced.
    public static async Task InstallAsync(Action<string> say)
    {
        var file = Path.Combine(Path.GetTempPath(), "MegaHubPlus-Update.exe");
        try
        {
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus-Updater");
            var json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/releases/tags/Beta");
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            string? url = null; long size = 0; string? digest = null;
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
                if (a.GetProperty("name").GetString() == "MegaHubPlus-Setup.exe")
                {
                    url = a.GetProperty("browser_download_url").GetString();
                    size = a.GetProperty("size").GetInt64();
                    if (a.TryGetProperty("digest", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.String) digest = d.GetString();
                    break;
                }
            if (url == null) throw new Exception("no installer found on GitHub");
            using (var resp = await http.GetAsync(url))
            {
                resp.EnsureSuccessStatusCode();
                await using var fs = File.Create(file);
                await resp.Content.CopyToAsync(fs);
            }
            SettingsView.VerifyInstaller(file, size, digest);
            AppLog.Write("update: downloaded and checked " + size + " bytes");
            say("Installing the update. The screen goes blank and the app opens again by itself in about 20 seconds.");
            await Task.Delay(800);
            Process.Start(new ProcessStartInfo(file, "/VERYSILENT /SUPPRESSMSGBOXES /NOCANCEL /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS") { UseShellExecute = true });
            ShellControl.SkipRestore = true;
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            AppLog.Write("update failed: " + ex.Message);
            try { File.Delete(file); } catch { }
            throw;
        }
    }
}
