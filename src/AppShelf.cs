using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace MegaHubPlus;

// One tile on Media Home. Id is "debrify", "stremio" or "custom"; Path is only used for custom apps.
public class ShelfEntry { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Path { get; set; } = ""; }

public record ShelfFound(string Path, string? Version);

// The apps on Media Home. Mega Hub + only starts them and downloads the official installer; nothing of their code is inside this app.
public static class AppShelf
{
    public const int Max = 6;

    public static readonly ShelfEntry[] BuiltIns =
    {
        new() { Id = "debrify", Name = "Debrify" },
        new() { Id = "stremio", Name = "Stremio" },
        new() { Id = "stremio-community", Name = "Stremio Community" },   // optional, made by other people; not on the shelf until you add it
        new() { Id = "magpie", Name = "Magpie" },                          // optional: scales any game window up
        new() { Id = "dlss-swapper", Name = "DLSS Swapper" },              // optional: updates the DLSS file inside games
    };

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, uint[] ids, uint n, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }
    const int GwlStyle = -16; const int Frame = 0x00C00000 | 0x00040000;   // title bar + sizing border

    // borderless and covering the whole screen, taskbar included. Returns true when it had to change something.
    static bool Cover(IntPtr h)
    {
        var mi = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(MonitorFromWindow(h, 2), ref mi)) return false;
        var style = GetWindowLong(h, GwlStyle);
        GetWindowRect(h, out var r);
        var m = mi.Monitor;
        if ((style & Frame) == 0 && r.L == m.L && r.T == m.T && r.R == m.R && r.B == m.B) return false;
        ShowWindow(h, 1);   // out of "maximized" first, or Windows keeps the taskbar
        SetWindowLong(h, GwlStyle, style & ~Frame);
        SetWindowPos(h, new IntPtr(-1), m.L, m.T, m.R - m.L, m.B - m.T, 0x0020 | 0x0040);   // frame changed + show, on top
        return true;
    }

    // in Shell mode the app is kept full screen: if it changes its own window, it is put back
    public static async Task Hold(Process p)
    {
        while (!p.HasExited)
        {
            await Task.Delay(1000);
            try { p.Refresh(); if (p.MainWindowHandle != IntPtr.Zero) Cover(p.MainWindowHandle); } catch { }
        }
    }

    // first run: Debrify and Stremio are on the shelf
    public static void Seed(AppSettings s)
    {
        if (s.ShelfSeeded) return;
        s.ShelfSeeded = true;
        if (s.Shelf.Count == 0) foreach (var b in BuiltIns.Take(2)) s.Shelf.Add(new ShelfEntry { Id = b.Id, Name = b.Name });
        s.Save();
    }

    // where the app is installed on this PC (read from Windows' own list of installed programs, then the Start menu)
    public static ShelfFound? Find(ShelfEntry e)
    {
        if (e.Id == "custom") return !string.IsNullOrEmpty(e.Path) && (File.Exists(e.Path) || Directory.Exists(e.Path)) ? new ShelfFound(e.Path, null) : null;
        try
        {
            foreach (var (hive, view) in new[] { (RegistryHive.CurrentUser, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32) })
            {
                using var root = RegistryKey.OpenBaseKey(hive, view).OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                if (root == null) continue;
                foreach (var name in root.GetSubKeyNames())
                {
                    using var k = root.OpenSubKey(name);
                    var dn = k?.GetValue("DisplayName") as string;
                    if (k == null || dn == null || !dn.Contains(e.Name, StringComparison.OrdinalIgnoreCase)) continue;
                    var ver = k.GetValue("DisplayVersion") as string;
                    var icon = (k.GetValue("DisplayIcon") as string ?? "").Trim().Trim('"');
                    var comma = icon.LastIndexOf(',');
                    if (comma > 3) icon = icon.Substring(0, comma).Trim('"');
                    if (icon.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(icon) && !System.IO.Path.GetFileName(icon).StartsWith("unins", StringComparison.OrdinalIgnoreCase)) return new ShelfFound(icon, ver);
                    var dir = (k.GetValue("InstallLocation") as string ?? "").Trim().Trim('"');
                    if (dir.Length > 0 && Directory.Exists(dir))
                    {
                        var exe = Directory.EnumerateFiles(dir, "*.exe").FirstOrDefault(f => System.IO.Path.GetFileName(f).Contains(e.Name, StringComparison.OrdinalIgnoreCase) && !System.IO.Path.GetFileName(f).StartsWith("unins", StringComparison.OrdinalIgnoreCase));
                        if (exe != null) return new ShelfFound(exe, ver);
                    }
                }
            }
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 3 };
            var progs = System.IO.Path.Combine(local, "Programs");
            if (Directory.Exists(progs))
            {
                var hit = Directory.EnumerateFiles(progs, e.Name + ".exe", opts).FirstOrDefault();
                if (hit != null) return new ShelfFound(hit, null);
            }
            foreach (var start in new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Environment.GetFolderPath(Environment.SpecialFolder.Programs) })
            {
                if (string.IsNullOrEmpty(start) || !Directory.Exists(start)) continue;
                var lnk = Directory.EnumerateFiles(start, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }).FirstOrDefault(f => System.IO.Path.GetFileNameWithoutExtension(f).Contains(e.Name, StringComparison.OrdinalIgnoreCase) && !f.Contains("uninstall", StringComparison.OrdinalIgnoreCase));
                if (lnk != null) return new ShelfFound(lnk, null);
            }
        }
        catch (Exception ex) { AppLog.Write("shelf find " + e.Name + ": " + ex.Message); }
        return null;
    }

    // the app's own icon, as large as Windows has it
    public static Avalonia.Media.Imaging.Bitmap? Icon(string path)
    {
        try
        {
            var h = new IntPtr[1]; var ids = new uint[1];
            if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && PrivateExtractIcons(path, 0, 256, 256, h, ids, 1, 0) > 0 && h[0] != IntPtr.Zero)
            {
                try { return ToAvalonia(System.Drawing.Icon.FromHandle(h[0])); } finally { DestroyIcon(h[0]); }
            }
            // a shortcut (.lnk) gets Windows' white arrow badge: use the program it points to instead
            if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var t = Type.GetTypeFromProgID("WScript.Shell");
                    if (t != null)
                    {
                        dynamic sh = Activator.CreateInstance(t)!;
                        dynamic lk = sh.CreateShortcut(path);
                        string target = lk.TargetPath ?? "";
                        if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(target) && PrivateExtractIcons(target, 0, 256, 256, h, ids, 1, 0) > 0 && h[0] != IntPtr.Zero)
                        {
                            try { return ToAvalonia(System.Drawing.Icon.FromHandle(h[0])); } finally { DestroyIcon(h[0]); }
                        }
                        if (File.Exists(target)) { using var ti = System.Drawing.Icon.ExtractAssociatedIcon(target); if (ti != null) return ToAvalonia(ti); }
                    }
                }
                catch (Exception ex) { AppLog.Write("shelf lnk icon: " + ex.Message); }
            }
            using var ic = System.Drawing.Icon.ExtractAssociatedIcon(path);
            return ic == null ? null : ToAvalonia(ic);
        }
        catch (Exception ex) { AppLog.Write("shelf icon: " + ex.Message); return null; }
    }

    static Avalonia.Media.Imaging.Bitmap ToAvalonia(System.Drawing.Icon ic)
    {
        using var bmp = ic.ToBitmap(); using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png); ms.Position = 0;
        return new Avalonia.Media.Imaging.Bitmap(ms);
    }

    // starts the app and makes its window fill the screen. proc is null when it could not be followed (a shortcut); started tells if it opened at all.
    public static async Task<(bool started, Process? proc)> StartAndFit(string path)
    {
        try
        {
            var isDir = Directory.Exists(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = isDir ? path : System.IO.Path.GetDirectoryName(path) ?? "" });
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return (true, null);
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            for (int i = 0; i < 50; i++)
            {
                await Task.Delay(500);
                foreach (var p in Process.GetProcessesByName(name))
                {
                    p.Refresh();
                    if (p.MainWindowHandle == IntPtr.Zero) continue;
                    Cover(p.MainWindowHandle);
                    SetForegroundWindow(p.MainWindowHandle);
                    return (true, p);
                }
            }
            return (true, null);
        }
        catch (Exception ex) { AppLog.Write("shelf start " + path + ": " + ex.Message); return (false, null); }
    }

    static string Norm(string? v) { if (v == null) return ""; v = v.Trim().TrimStart('v', 'V'); var i = v.IndexOfAny(new[] { '-', '+', ' ' }); return i > 0 ? v.Substring(0, i) : v; }

    // Download (not installed) or Update (installed). Returns the message to show.
    public static async Task<string> InstallOrUpdate(ShelfEntry e, ShelfFound? have)
    {
        try
        {
            if (e.Id == "stremio")
            {
                if (have != null) return "Stremio updates itself. Open it and it will offer the new version.";
                Process.Start(new ProcessStartInfo("https://www.stremio.com/downloads") { UseShellExecute = true });
                return "Opened the official Stremio download page in your browser. Install it, then come back here.";
            }
            if (e.Id == "stremio-community")
            {
                Process.Start(new ProcessStartInfo("https://github.com/Zaarrg/stremio-community-v5/releases") { UseShellExecute = true });
                return "Opened the Stremio Community releases page in your browser. It is made by other people, not Stremio. Pick the x64 installer, install it, then come back here.";
            }
            if (e.Id == "magpie")
            {
                Process.Start(new ProcessStartInfo("https://github.com/Blinue/Magpie/releases") { UseShellExecute = true });
                return "Opened the Magpie releases page in your browser. It is made by other people. Download the latest version, install it, then come back here.";
            }
            if (e.Id == "dlss-swapper")
            {
                Process.Start(new ProcessStartInfo("https://github.com/beeradmoore/dlss-swapper/releases") { UseShellExecute = true });
                return "Opened the DLSS Swapper releases page in your browser. It is made by other people. Download the latest version, install it, then come back here.";
            }
            if (e.Id == "debrify")
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus");
                using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/varunsalian/debrify/releases?per_page=10"));
                string? url = null, tag = null, file = null;
                foreach (var rel in doc.RootElement.EnumerateArray())
                {
                    foreach (var a in rel.GetProperty("assets").EnumerateArray())
                    {
                        var n = a.GetProperty("name").GetString() ?? "";
                        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && n.Contains("setup", StringComparison.OrdinalIgnoreCase)) { url = a.GetProperty("browser_download_url").GetString(); file = n; tag = rel.GetProperty("tag_name").GetString(); break; }
                    }
                    if (url != null) break;
                }
                if (url == null || file == null) return "Could not find the Windows installer on Debrify's release page.";
                if (have?.Version != null && Norm(have.Version) == Norm(tag)) return "Debrify is up to date (" + have.Version + ").";
                var dest = System.IO.Path.Combine(System.IO.Path.GetTempPath(), file);
                await using (var src = await http.GetStreamAsync(url)) await using (var fs = File.Create(dest)) await src.CopyToAsync(fs);
                Process.Start(new ProcessStartInfo(dest) { UseShellExecute = true });
                return "Debrify " + Norm(tag) + " downloaded. Finish its installer window, then press A to open it.";
            }
            return "This app updates itself.";
        }
        catch (Exception ex) { AppLog.Write("shelf install " + e.Name + ": " + ex.Message); return "Could not download " + e.Name + ". Check your internet connection and try again."; }
    }
}
