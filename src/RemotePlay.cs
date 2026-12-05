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

    // finds a Sunshine that is already on this PC, wherever it was installed: the normal folder, the Windows service, the uninstall list, or a running copy
    public static string Chosen = "";   // sunshine.exe the person picked by hand (saved in settings)

    static string? ExePath()
    {
        if (!string.IsNullOrEmpty(Chosen) && File.Exists(Chosen)) return Chosen;
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            if (string.IsNullOrEmpty(root)) continue;
            var p = Path.Combine(root, "Sunshine", "sunshine.exe");
            if (File.Exists(p)) return p;
        }
        if (!OperatingSystem.IsWindows()) return null;
        try   // the Windows service points at the real file
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SunshineService");
            var img = (k?.GetValue("ImagePath") as string ?? "").Trim();
            if (img.StartsWith("\"")) { var e = img.IndexOf('"', 1); if (e > 1) img = img.Substring(1, e - 1); }
            else { var e = img.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (e > 0) img = img.Substring(0, e + 4); }
            if (img.Length > 0 && File.Exists(img)) return img;
        }
        catch { }
        try   // the list of installed programs
        {
            foreach (var hive in new[] { Microsoft.Win32.Registry.LocalMachine, Microsoft.Win32.Registry.CurrentUser })
            {
                using var u = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (u == null) continue;
                foreach (var n in u.GetSubKeyNames())
                {
                    using var a = u.OpenSubKey(n);
                    if (!string.Equals(a?.GetValue("DisplayName") as string, "Sunshine", StringComparison.OrdinalIgnoreCase)) continue;
                    var loc = a?.GetValue("InstallLocation") as string;
                    if (!string.IsNullOrEmpty(loc) && File.Exists(Path.Combine(loc, "sunshine.exe"))) return Path.Combine(loc, "sunshine.exe");
                }
            }
        }
        catch { }
        try   // a copy that is running right now (for example a portable one)
        {
            foreach (var pr in Process.GetProcessesByName("sunshine")) { try { var f = pr.MainModule?.FileName; if (!string.IsNullOrEmpty(f)) return f; } catch { } }
        }
        catch { }
        return null;
    }

    public static bool Installed => ExePath() != null;
    public static string ExePathPublic() => ExePath() ?? "";
    static string Where(string? exe) => exe == null ? "" : Path.GetDirectoryName(exe) ?? "";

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


    // looks in the usual places (and a few folders deep on each drive) for a sunshine.exe, so the person can pick theirs from a list
    public static List<string> FindCandidates()
    {
        var found = new List<string>();
        var roots = new List<(string path, int depth)>();
        string F(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
        foreach (var r in new[] { F(Environment.SpecialFolder.ProgramFiles), F(Environment.SpecialFolder.ProgramFilesX86), Path.Combine(F(Environment.SpecialFolder.LocalApplicationData), "Programs"), F(Environment.SpecialFolder.ApplicationData), F(Environment.SpecialFolder.UserProfile) + "\\Downloads", F(Environment.SpecialFolder.DesktopDirectory), F(Environment.SpecialFolder.MyDocuments), F(Environment.SpecialFolder.UserProfile) + "\\scoop\\apps", "C:\\ProgramData\\chocolatey\\lib" })
            if (!string.IsNullOrEmpty(r) && Directory.Exists(r)) roots.Add((r, 4));
        try { foreach (var d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Fixed && d.IsReady) roots.Add((d.RootDirectory.FullName, 3)); } catch { }
        var stop = DateTime.UtcNow.AddSeconds(8);
        void Walk(string dir, int depth)
        {
            if (DateTime.UtcNow > stop || depth < 0) return;
            try
            {
                var exe = Path.Combine(dir, "sunshine.exe");
                if (File.Exists(exe) && !found.Contains(exe, StringComparer.OrdinalIgnoreCase)) found.Add(exe);
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    var n = Path.GetFileName(sub).ToLowerInvariant();
                    if (n is "windows" or "$recycle.bin" or "system volume information" or "node_modules" or ".git" or "microsoft") continue;
                    Walk(sub, depth - 1);
                }
            }
            catch { }
        }
        foreach (var (path, depth) in roots) Walk(path, depth);
        return found;
    }

    // use this sunshine.exe (it is remembered)
    public static void Choose(AppSettings s, string exe) { Chosen = exe; s.SunshinePath = exe; s.Save(); }

    static bool InProgramFiles(string p) =>
        p.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), StringComparison.OrdinalIgnoreCase) || p.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), StringComparison.OrdinalIgnoreCase);

    // true when Sunshine was put in by its normal Windows installer (then the same installer can update it in place)
    static bool InstalledByMsi()
    {
        try
        {
            if (!OperatingSystem.IsWindows()) return false;
            foreach (var hive in new[] { Microsoft.Win32.Registry.LocalMachine, Microsoft.Win32.Registry.CurrentUser })
            {
                using var u = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"); if (u == null) continue;
                foreach (var n in u.GetSubKeyNames())
                {
                    using var a = u.OpenSubKey(n);
                    if (string.Equals(a?.GetValue("DisplayName") as string, "Sunshine", StringComparison.OrdinalIgnoreCase)) return Convert.ToInt32(a?.GetValue("WindowsInstaller") ?? 0) == 1;
                }
            }
        }
        catch { }
        return false;
    }

    // Sunshine that came as a plain folder (the portable zip): download the newest portable zip and copy it over the same folder
    static async Task<string> PortableUpdate(JsonDocument doc, string tag, string exe)
    {
        string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "ARM64" : "AMD64";
        string? url = null;
        foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            var n = a.GetProperty("name").GetString() ?? "";
            if (n.Contains("windows", StringComparison.OrdinalIgnoreCase) && n.Contains(arch, StringComparison.OrdinalIgnoreCase) && n.Contains("portable", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            { url = a.GetProperty("browser_download_url").GetString(); break; }
        }
        if (url == null) return "Sunshine is on this PC (" + Path.GetDirectoryName(exe) + ") but I could not find a matching portable download. Update it the way you installed it.";
        var mine = Version().Split('+')[0].TrimStart('v');
        if (mine.Length > 0 && tag.TrimStart('v').StartsWith(mine, StringComparison.OrdinalIgnoreCase)) return "Sunshine is already up to date (" + tag + ").";
        var tmp = Path.Combine(Path.GetTempPath(), "MegaHubPlus", "sunshine-new"); try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        Directory.CreateDirectory(tmp);
        var zip = Path.Combine(tmp, "s.zip");
        using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead)) { resp.EnsureSuccessStatusCode(); await using var fs = File.Create(zip); await resp.Content.CopyToAsync(fs); }
        var ex = Path.Combine(tmp, "x"); System.IO.Compression.ZipFile.ExtractToDirectory(zip, ex, true);
        var newExe = Directory.EnumerateFiles(ex, "sunshine.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (newExe == null) return "The download did not contain Sunshine.";
        var src = Path.GetDirectoryName(newExe)!; var dst = Path.GetDirectoryName(exe)!;
        foreach (var pr in Process.GetProcessesByName("sunshine")) { try { pr.Kill(); pr.WaitForExit(4000); } catch { } }
        foreach (var f in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(src, f);
            if (rel.StartsWith("config", StringComparison.OrdinalIgnoreCase)) continue;   // keep their settings and logins
            var to = Path.Combine(dst, rel); Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(f, to, true);
        }
        try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = dst }); } catch { }
        return "Sunshine was updated to " + tag + " in " + dst + ". Your settings and logins were kept.";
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
            var have = ExePath();
            if (have != null && !InProgramFiles(have) && !InstalledByMsi()) return await PortableUpdate(doc, tag, have);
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
            if (file.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo("msiexec.exe", "/i \"" + file + "\" /passive /norestart") { UseShellExecute = true });
            else Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            return "Sunshine " + tag + " is installing by itself. Press Yes if Windows asks, then wait a minute.";
        }
        catch (Exception ex) { AppLog.Write("sunshine: " + ex.Message); return "Could not get Sunshine: " + ex.Message; }
    }

    // Sunshine's own page (on this PC only) where a phone's pairing PIN is typed in
    public static void OpenPairPage()
    {
        try { Process.Start(new ProcessStartInfo("https://localhost:47990/pin") { UseShellExecute = true }); } catch { }
    }

    // ---- console remote: the official apps (Sony PS Remote Play, Microsoft Xbox app) are started from here
    static string? PsPath()
    {
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
        {
            if (string.IsNullOrEmpty(root)) continue;
            var p = Path.Combine(root, "Sony", "PS Remote Play", "RemotePlay.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }
    public static Action<string>? OpenWeb;   // MainWindow: opens a page inside Mega Hub +
    public static bool PsInstalled => PsPath() != null;
    public static bool OpenPs()
    {
        try { var p = PsPath(); if (p == null) { if (OpenWeb != null) OpenWeb("https://www.playstation.com/remote-play/"); else Process.Start(new ProcessStartInfo("https://www.playstation.com/remote-play/") { UseShellExecute = true }); return false; } Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); return true; } catch { return false; }
    }
    // PlayStation (your own PS4/PS5, at home): chiaki-ng, a free AGPL-3.0 open-source client (github.com/chiaki-ng/chiaki-ng), kept unchanged in its own folder. No Windows prompt is needed.
    static string ChDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MegaHubPlus", "chiaki-ng");
    static string? ChPath()
    {
        try { return Directory.Exists(ChDir) ? Directory.EnumerateFiles(ChDir, "chiaki.exe", SearchOption.AllDirectories).FirstOrDefault() : null; } catch { return null; }
    }
    public static bool ChInstalled => ChPath() != null;
    public static bool OpenCh() { try { var p = ChPath(); if (p == null) return false; Process.Start(new ProcessStartInfo(p) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(p)! }); return true; } catch { return false; } }
    public static async Task<string> ChInstallOrUpdate()
    {
        try
        {
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/chiaki-ng/chiaki-ng/releases/latest"));
            var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";
            string? url = null, name = null;
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
            {
                var n = a.GetProperty("name").GetString() ?? "";
                if (n.Contains("win_" + arch, StringComparison.OrdinalIgnoreCase) && n.Contains("portable", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { url = a.GetProperty("browser_download_url").GetString(); name = n; break; }
            }
            if (url == null || name == null) return "Could not find the PlayStation streaming download on its page.";
            var tmp = Path.Combine(Path.GetTempPath(), "MegaHubPlus"); Directory.CreateDirectory(tmp);
            var zip = Path.Combine(tmp, name);
            using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                await using var fs = File.Create(zip);
                await resp.Content.CopyToAsync(fs);
            }
            if (Directory.Exists(ChDir)) Directory.Delete(ChDir, true);
            System.IO.Compression.ZipFile.ExtractToDirectory(zip, ChDir);
            return ChPath() != null ? "PlayStation streaming " + tag + " is ready. Press it again to open." : "Downloaded, but could not find the program inside.";
        }
        catch (Exception ex) { AppLog.Write("chiaki: " + ex.Message); return "Could not get PlayStation streaming: " + ex.Message + " (close it first if it is open)"; }
    }

    // Xbox (your own console, at home): Greenlight, a free MIT-licensed open-source client by unknownskl. Only its home streaming is used, never cloud gaming.
    static string? GlPath()
    {
        foreach (var root in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
            foreach (var d in new[] { "greenlight", "Greenlight" })
            {
                var p = Path.Combine(root, d, "Greenlight.exe");
                if (File.Exists(p)) return p;
            }
        return null;
    }
    public static bool GlInstalled => GlPath() != null;
    public static string GlStatus() { var p = GlPath(); if (p == null) return "Not installed"; try { return "Installed " + FileVersionInfo.GetVersionInfo(p).ProductVersion; } catch { return "Installed"; } }
    public static bool OpenGl() { try { var p = GlPath(); if (p == null) return false; Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); return true; } catch { return false; } }
    public static async Task<string> GlInstallOrUpdate()
    {
        try
        {
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/unknownskl/greenlight/releases/latest"));
            var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
            string? url = null, name = null;
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
            {
                var n = a.GetProperty("name").GetString() ?? "";
                if (n.StartsWith("Greenlight-Setup", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { url = a.GetProperty("browser_download_url").GetString(); name = n; break; }
            }
            if (url == null || name == null) return "Could not find the Greenlight installer on its page.";
            var dir = Path.Combine(Path.GetTempPath(), "MegaHubPlus"); Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, name);
            using (var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                await using var fs = File.Create(file);
                await resp.Content.CopyToAsync(fs);
            }
            Process.Start(new ProcessStartInfo(file, "/S") { UseShellExecute = true });
            return "Greenlight " + tag + " is installing by itself. Wait a minute, then press the Xbox button again.";
        }
        catch (Exception ex) { AppLog.Write("greenlight: " + ex.Message); return "Could not get Greenlight: " + ex.Message; }
    }

    // Windows' own "Cast" panel (Win+K) lists TVs and screens that can show this PC
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);
    public static void CastPanel()
    {
        keybd_event(0x5B, 0, 0, IntPtr.Zero); keybd_event(0x4B, 0, 0, IntPtr.Zero);
        keybd_event(0x4B, 0, 2, IntPtr.Zero); keybd_event(0x5B, 0, 2, IntPtr.Zero);
    }

    // Optional window upscaler (Magpie, GPL-3, github.com/Blinue/Magpie): scales a streaming window (Moonlight, Greenlight, Remote Play) up on this PC.
    public static string? MagpieExe()
    {
        try
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Magpie");
            if (Directory.Exists(d)) { var f = Directory.EnumerateFiles(d, "Magpie.exe", SearchOption.AllDirectories).FirstOrDefault(); if (f != null) return f; }
            var r = AppShelf.Find(new ShelfEntry { Id = "magpie", Name = "Magpie" });
            return r != null && r.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? r.Path : null;
        }
        catch { return null; }
    }
    public static bool MagpieRunning() { try { return Process.GetProcessesByName("Magpie").Length > 0; } catch { return false; } }
    public static void MagpieStop() { try { foreach (var p in Process.GetProcessesByName("Magpie")) { try { p.Kill(); } catch { } } } catch { } }
    public static async Task<string> MagpieGet()
    {
        try
        {
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/Blinue/Magpie/releases/latest"));
            var a = doc.RootElement.GetProperty("assets").EnumerateArray()
                .Select(x => (n: x.GetProperty("name").GetString() ?? "", u: x.GetProperty("browser_download_url").GetString() ?? ""))
                .Where(x => x.n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && x.n.Contains("x64", StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
            if (a.u == "") { Process.Start(new ProcessStartInfo("https://github.com/Blinue/Magpie/releases") { UseShellExecute = true }); return "No simple download found, so the official Magpie page is open in your browser. Install it there, then come back."; }
            var dest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Magpie");
            var tmp = Path.Combine(Path.GetTempPath(), "mhp-" + a.n);
            await using (var src = await http.GetStreamAsync(a.u)) await using (var fs = File.Create(tmp)) await src.CopyToAsync(fs);
            Directory.CreateDirectory(dest);
            System.IO.Compression.ZipFile.ExtractToDirectory(tmp, dest, true);
            try { File.Delete(tmp); } catch { }
            return MagpieExe() != null ? "Magpie is ready (from its official GitHub page). Press A on the upscaler row to start it." : "Downloaded, but could not find Magpie.exe inside. Open the official page and install it.";
        }
        catch (Exception ex) { AppLog.Write("magpie: " + ex.Message); return "Could not get Magpie. Check your internet connection."; }
    }
}
