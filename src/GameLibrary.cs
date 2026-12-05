using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MegaHubPlus;

// Reads installed Steam games straight from Steam's own files. No login, no setup.
public static class GameLibrary
{
    static Game[]? cached;
    public static string Info = "Steam not checked yet.";
    static readonly Dictionary<string, Bitmap?> bitmaps = new();

    static AppSettings? settings;
    public static void Configure(AppSettings s) => settings = s;
    public static void Reload() => cached = null;

    public static Game[] Games => cached ??= (settings == null || settings.UseSteam ? LoadSteam() : Array.Empty<Game>()).Concat(settings == null || settings.UseEpic ? LoadEpic() : Array.Empty<Game>()).Concat(settings == null || settings.UseGog ? LoadGog() : Array.Empty<Game>()).Concat(settings == null || settings.UseXbox ? LoadXbox() : Array.Empty<Game>()).Concat(settings == null || settings.UseUbisoft ? LoadUbisoft() : Array.Empty<Game>()).Concat(settings == null || settings.UseEa ? LoadEa() : Array.Empty<Game>()).Concat(settings == null || settings.UseRockstar ? LoadRockstar() : Array.Empty<Game>()).Concat(LoadManual()).Concat(LoadRoms()).Select(WithCustomCover).OrderBy(g => g.Source != null && g.Source.StartsWith("Emu:") ? 1 : 0).ThenBy(g => g.Source != null && g.Source.StartsWith("Emu:") ? g.Source : "", StringComparer.OrdinalIgnoreCase).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToArray();
    // a poster you picked yourself wins over the automatic one
    static Game WithCustomCover(Game g) { try { var f = GameRowStyle.CustomCover(g); return File.Exists(f) ? g with { CoverPath = f } : g; } catch { return g; } }

    // Epic Games Launcher keeps one small file per installed game
    static IEnumerable<Game> LoadEpic()
    {
        var list = new List<Game>();
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
            if (!Directory.Exists(dir)) return list;
            int n = 0;
            foreach (var f in Directory.EnumerateFiles(dir, "*.item"))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(f));
                    var r = doc.RootElement;
                    string? Str(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String ? v.GetString() : null;
                    var name = Str("DisplayName"); var loc = Str("InstallLocation"); var launch = Str("LaunchExecutable");
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(loc) || string.IsNullOrEmpty(launch)) continue;
                    var exe = Path.Combine(loc, launch);
                    if (!File.Exists(exe)) continue;
                    var pal = Palette[(n++) % Palette.Length];
                    list.Add(new Game(name, pal[0], pal[1], null, null, null, null, loc, 0, exe, "Epic Games"));
                }
                catch { }
            }
        }
        catch (Exception e) { AppLog.Write("epic: " + e.Message); }
        return list;
    }

    // GOG Galaxy / GOG installers register every game in the registry
    static IEnumerable<Game> LoadGog()
    {
        var list = new List<Game>();
        try
        {
            using var games = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games");
            if (games == null) return list;
            int n = 0;
            foreach (var id in games.GetSubKeyNames())
            {
                using var k = games.OpenSubKey(id);
                var name = k?.GetValue("gameName") as string; var exe = k?.GetValue("exe") as string; var path = k?.GetValue("path") as string;
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(exe) || !File.Exists(exe)) continue;
                var pal = Palette[(n++) % Palette.Length];
                list.Add(new Game(name, pal[0], pal[1], null, null, null, null, path, 0, exe, "GOG"));
            }
        }
        catch (Exception e) { AppLog.Write("gog: " + e.Message); }
        return list;
    }

    // Xbox app / Microsoft Store games installed in a "XboxGames" folder on any drive
    static IEnumerable<Game> LoadXbox()
    {
        var list = new List<Game>();
        try
        {
            int n = 0;
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                var root = Path.Combine(drive.RootDirectory.FullName, "XboxGames");
                if (!Directory.Exists(root)) continue;
                foreach (var dir in Directory.EnumerateDirectories(root))
                {
                    try
                    {
                        var cfg = Path.Combine(dir, "Content", "MicrosoftGame.config");
                        if (!File.Exists(cfg)) continue;
                        var x = System.Xml.Linq.XDocument.Load(cfg).Root; if (x == null) continue;
                        var ident = x.Element("Identity")?.Attribute("Name")?.Value;
                        var exe = x.Descendants("Executable").FirstOrDefault();
                        var appId = exe?.Attribute("Id")?.Value ?? "Game";
                        var name = x.Descendants("ShellVisuals").FirstOrDefault()?.Attribute("DefaultDisplayName")?.Value;
                        if (string.IsNullOrEmpty(name) || name.StartsWith("ms-resource")) name = Path.GetFileName(dir);
                        if (ident == null) continue;
                        var pal = Palette[(n++) % Palette.Length];
                        list.Add(new Game(name, pal[0], pal[1], ident + "|" + appId, null, null, null, Path.Combine(dir, "Content"), 0, null, "Xbox"));
                    }
                    catch { }
                }
            }
        }
        catch (Exception e) { AppLog.Write("xbox: " + e.Message); }
        return list;
    }

    // Ubisoft Connect lists each install in the registry (launched through its own link)
    static IEnumerable<Game> LoadUbisoft()
    {
        var list = new List<Game>();
        try
        {
            using var installs = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs");
            if (installs == null) return list;
            int n = 0;
            foreach (var id in installs.GetSubKeyNames())
            {
                using var k = installs.OpenSubKey(id);
                var dir = (k?.GetValue("InstallDir") as string)?.Replace('/', '\\');
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                var name = Path.GetFileName(dir.TrimEnd('\\'));
                var pal = Palette[(n++) % Palette.Length];
                list.Add(new Game(name, pal[0], pal[1], id, null, null, null, dir, 0, null, "Ubisoft"));
            }
        }
        catch (Exception e) { AppLog.Write("ubisoft: " + e.Message); }
        return list;
    }

    // EA app / Origin: games register in the registry with an install folder
    static IEnumerable<Game> LoadEa()
    {
        var list = new List<Game>();
        try
        {
            using var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Origin Games");
            if (root == null) return list;
            int n = 0;
            foreach (var id in root.GetSubKeyNames())
            {
                using var k = root.OpenSubKey(id);
                var dir = k?.GetValue("InstallDir") as string; var exe = k?.GetValue("DiPManifestPath") as string;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                var game = Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly).Where(f => !SkipExe.Any(s => Path.GetFileName(f).Contains(s, StringComparison.OrdinalIgnoreCase))).OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                if (game == null) continue;
                var pal = Palette[(n++) % Palette.Length];
                list.Add(new Game(Path.GetFileName(dir.TrimEnd('\\')), pal[0], pal[1], null, null, null, null, dir, 0, game, "EA"));
            }
        }
        catch (Exception e) { AppLog.Write("ea: " + e.Message); }
        return list;
    }

    // Rockstar Games Launcher: each installed game has a registry entry with its folder
    static IEnumerable<Game> LoadRockstar()
    {
        var list = new List<Game>();
        try
        {
            using var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Rockstar Games");
            if (root == null) return list;
            int n = 0;
            foreach (var name in root.GetSubKeyNames())
            {
                if (name.Equals("Launcher", StringComparison.OrdinalIgnoreCase) || name.Equals("Rockstar Games Social Club", StringComparison.OrdinalIgnoreCase)) continue;
                using var k = root.OpenSubKey(name);
                var dir = k?.GetValue("InstallFolder") as string;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                var exe = Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly).Where(f => !SkipExe.Any(s => Path.GetFileName(f).Contains(s, StringComparison.OrdinalIgnoreCase))).OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                if (exe == null) continue;
                var pal = Palette[(n++) % Palette.Length];
                list.Add(new Game(name, pal[0], pal[1], null, null, null, null, dir, 0, exe, "Rockstar"));
            }
        }
        catch (Exception e) { AppLog.Write("rockstar: " + e.Message); }
        return list;
    }

    static readonly string[] SkipExe = { "unins", "crash", "setup", "redist", "vc_", "dxsetup", "dotnet", "installer", "launcher_helper", "uninstall", "updater" };

    // games the player pointed us to: every sub-folder with a program in it is one game (or the folder itself)
    static IEnumerable<Game> LoadManual()
    {
        var list = new List<Game>();
        if (settings == null) return list;
        int n = 0;
        foreach (var root in settings.GameFolders.ToList())
        {
            try
            {
                if (!Directory.Exists(root)) continue;
                var dirs = Directory.EnumerateDirectories(root).ToList();
                var candidates = dirs.Count > 0 ? dirs : new List<string> { root };
                if (dirs.Count > 0 && BestExe(root, null) != null) candidates.Add(root);
                foreach (var d in candidates)
                {
                    var exe = BestExe(d, Path.GetFileName(d));
                    if (exe == null) continue;
                    var title = Path.GetFileName(d.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    if (string.IsNullOrEmpty(title)) title = Path.GetFileNameWithoutExtension(exe);
                    var pal = Palette[(n++) % Palette.Length];
                    long size = 0; try { size = new FileInfo(exe).Length; } catch { }
                    list.Add(new Game(title, pal[0], pal[1], null, null, null, null, d, size, exe));
                }
            }
            catch (Exception e) { AppLog.Write("manual games: " + e.Message); }
        }
        return list;
    }

    // game files for emulators inside the game folders you added (PlayStation, Nintendo and so on). You bring your own games.
    static IEnumerable<Game> LoadRoms()
    {
        var list = new List<Game>();
        if (settings == null) return list;
        int n = 0;
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 4 };
        foreach (var root in settings.GameFolders.ToList())
        {
            try
            {
                if (!Directory.Exists(root)) continue;
                foreach (var f in Directory.EnumerateFiles(root, "*.*", opts))
                {
                    var id = EmuCatalog.EmuFor(f);
                    if (id == null) continue;
                    var emu = EmuCatalog.All.First(x => x.Id == id);
                    var title = System.Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(f), @"\s*[\(\[][^\)\]]*[\)\]]", "").Trim();
                    if (title.Length == 0) title = Path.GetFileNameWithoutExtension(f);
                    var pal = Palette[(n++) % Palette.Length];
                    long size = 0; try { size = new FileInfo(f).Length; } catch { }
                    list.Add(new Game(title, pal[0], pal[1], null, null, null, null, f, size, null, "Emu:" + id));
                }
            }
            catch (Exception e) { AppLog.Write("rom games: " + e.Message); }
        }
        return list;
    }

    // the program that starts a game: one named like the folder, else the biggest one that isn't an installer or helper
    static string? BestExe(string dir, string? name)
    {
        try
        {
            var exes = Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(f => !SkipExe.Any(s => Path.GetFileName(f).Contains(s, StringComparison.OrdinalIgnoreCase))).ToList();
            if (exes.Count == 0)
            {
                // some games keep it one level down (bin, game, x64)
                foreach (var sub in Directory.EnumerateDirectories(dir).Take(8))
                    exes.AddRange(Directory.EnumerateFiles(sub, "*.exe", SearchOption.TopDirectoryOnly)
                        .Where(f => !SkipExe.Any(s => Path.GetFileName(f).Contains(s, StringComparison.OrdinalIgnoreCase))));
            }
            if (exes.Count == 0) return null;
            if (name != null)
            {
                var same = exes.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Replace(" ", "").Equals(name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase));
                if (same != null) return same;
            }
            return exes.OrderByDescending(f => new FileInfo(f).Length).First();
        }
        catch { return null; }
    }

    static readonly string[][] Palette =
    {
        new[] { "#1B2A6B", "#E0703A" }, new[] { "#2A1050", "#E040A0" }, new[] { "#12402E", "#7DB36B" },
        new[] { "#5A0F18", "#E0603A" }, new[] { "#10394F", "#40C0D0" }, new[] { "#3A2A10", "#E0B040" },
    };

    public static string? SteamPath()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (key?.GetValue("SteamPath") is string p && Directory.Exists(p)) return p;
        }
        catch { }
        foreach (var guess in new[] { @"C:\Program Files (x86)\Steam", @"C:\Program Files\Steam" })
            if (Directory.Exists(guess)) return guess;
        return null;
    }

    static Game[] LoadSteam()
    {
        try
        {
            var steam = SteamPath();
            if (steam == null) { Info = "Steam was not found on this PC."; return Array.Empty<Game>(); }

            var libs = new List<string> { steam };
            var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"(.+?)\""))
                {
                    var lib = m.Groups[1].Value.Replace("\\\\", "\\");
                    if (Directory.Exists(lib) && !libs.Contains(lib, StringComparer.OrdinalIgnoreCase)) libs.Add(lib);
                }

            var list = new List<Game>();
            var seen = new HashSet<string>();
            foreach (var lib in libs)
            {
                var apps = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(apps)) continue;
                foreach (var file in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
                {
                    var text = File.ReadAllText(file);
                    var flags = Regex.Match(text, "\"StateFlags\"\\s+\"(\\d+)\"").Groups[1].Value;
                    if (!int.TryParse(flags, out var sf) || (sf & 4) == 0) continue; // only fully installed games
                    var id = Regex.Match(text, "\"appid\"\\s+\"(\\d+)\"").Groups[1].Value;
                    var name = Regex.Match(text, "\"name\"\\s+\"(.*?)\"").Groups[1].Value;
                    if (id == "" || name == "" || !seen.Add(id)) continue;
                    if (name.StartsWith("Steamworks", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("Proton", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase)) continue;
                    var instDir = Regex.Match(text, "\"installdir\"\\s+\"(.*?)\"").Groups[1].Value;
                    long.TryParse(Regex.Match(text, "\"SizeOnDisk\"\\s+\"(\\d+)\"").Groups[1].Value, out var sizeOnDisk);
                    var folder = instDir == "" ? null : Path.Combine(apps, "common", instDir);
                    var pal = Palette[int.Parse(id) % Palette.Length];
                    list.Add(new Game(name, pal[0], pal[1], id,
                        FindArt(steam, id, "library_600x900"), FindArt(steam, id, "library_hero"), FindArt(steam, id, "logo", "png"), folder, sizeOnDisk));
                }
            }
            Info = "Steam found at " + steam + ". Libraries checked: " + libs.Count + ". Installed games found: " + list.Count + ".";
            return list.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception e) { Info = "Steam reading failed: " + e.Message; return Array.Empty<Game>(); }
    }

    static string? FindArt(string steam, string appId, string kind, string ext = "jpg")
    {
        try
        {
            var root = Path.Combine(steam, "appcache", "librarycache");
            var old = Path.Combine(root, appId + "_" + kind + "." + ext);
            if (File.Exists(old)) return old;
            var dir = Path.Combine(root, appId);
            if (Directory.Exists(dir))
                return Directory.EnumerateFiles(dir, kind + "." + ext, SearchOption.AllDirectories).FirstOrDefault();
        }
        catch { }
        return null;
    }

    public static Bitmap? LoadBitmap(string? path)
    {
        if (path == null) return null;
        if (!bitmaps.TryGetValue(path, out var bmp))
        {
            try { bmp = new Bitmap(path); } catch { bmp = null; }
            bitmaps[path] = bmp;
        }
        return bmp;
    }

    public static IBrush? ArtBrush(string? path, Stretch stretch = Stretch.UniformToFill)
    {
        if (path == null) return null;
        if (!bitmaps.TryGetValue(path, out var bmp))
        {
            try { bmp = new Bitmap(path); } catch { bmp = null; }
            bitmaps[path] = bmp;
        }
        return bmp == null ? null : new ImageBrush(bmp) { Stretch = stretch, AlignmentY = stretch == Stretch.Uniform ? AlignmentY.Top : AlignmentY.Center, AlignmentX = AlignmentX.Center };
    }

    public static Game? Running;

    // programs that run from the game's folder
    static readonly Dictionary<string, HashSet<string>> exeCache = new();
    static HashSet<string> ExeNames(string folder)
    {
        if (exeCache.TryGetValue(folder, out var c)) return c;
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var f in Directory.EnumerateFiles(folder, "*.exe", SearchOption.AllDirectories).Take(200))
            {
                var n = Path.GetFileNameWithoutExtension(f);
                if (n.Contains("unins", StringComparison.OrdinalIgnoreCase) || n.Contains("redist", StringComparison.OrdinalIgnoreCase) || n.Contains("setup", StringComparison.OrdinalIgnoreCase) || n.Contains("crash", StringComparison.OrdinalIgnoreCase) || n.StartsWith("vc_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("dx", StringComparison.OrdinalIgnoreCase)) continue;
                set.Add(n);
            }
        }
        catch { }
        exeCache[folder] = set;
        return set;
    }

    static List<Process> RunningProcesses(Game g)
    {
        var res = new List<Process>();
        if (string.IsNullOrEmpty(g.Folder)) return res;
        // folders are saved with / in places, Windows reports \ : compare them the same way
        static string Norm(string x) => x.Replace('/', '\\').TrimEnd('\\') + "\\";
        var root = Norm(g.Folder);
        var exeNames = ExeNames(g.Folder);
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                var f = ImagePath(p);
                if (f != null) { if (Norm(f).StartsWith(root, StringComparison.OrdinalIgnoreCase)) res.Add(p); }
                else if (exeNames.Contains(p.ProcessName)) res.Add(p);   // Windows would not tell us the path (protected process): match by the game's program names
            }
            catch { }
        }
        return res;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder name, ref int size);

    // the program's file, also for games that run as administrator (Process.MainModule is refused for those)
    static string? ImagePath(Process p)
    {
        var h = OpenProcess(0x1000, false, p.Id);   // query limited information
        if (h == IntPtr.Zero) return null;
        try { var sb = new System.Text.StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; }
        finally { CloseHandle(h); }
    }

    public static bool IsRunning(Game g) => RunningProcesses(g).Count > 0;

    // closes the game politely, then by force; reports each step
    public static async Task<bool> Quit(Game g, Action<string> step)
    {
        step("Closing " + g.Title + "...");
        var ps = RunningProcesses(g);
        foreach (var p in ps) { try { p.CloseMainWindow(); } catch { } }
        for (int i = 0; i < 16 && RunningProcesses(g).Count > 0; i++) await Task.Delay(500);
        foreach (var p in RunningProcesses(g)) { try { p.Kill(true); } catch { } }
        await Task.Delay(800);
        bool gone = RunningProcesses(g).Count == 0;
        if (!gone) { step("Could not close it. If it runs as administrator, close it yourself."); return false; }
        if (g.Source == null || g.Source == "Steam" || g.Source == "Epic Games")
        {
            // the store sends the save to its cloud right after the game closes
            step("Saving to cloud...");
            await Task.Delay(4000);
        }
        step("Saved ✓");
        await Task.Delay(600);
        return true;
    }

    // messages while a game is starting (the game page shows them)
    public static event Action<string>? LaunchStatus;
    static void Tell(string m) { AppLog.Write("launch: " + m); try { LaunchStatus?.Invoke(m); } catch { } }
    static bool SteamUp() { try { return Process.GetProcessesByName("steamwebhelper").Length > 0 || Process.GetProcessesByName("steam").Length > 0; } catch { return false; } }

    // Steam first (a game started while Steam is still opening is lost), then the game, then wait and say what is happening
    static async Task LaunchSteamAsync(Game g)
    {
        try
        {
            if (!SteamUp())
            {
                Tell("Starting Steam first...");
                Process.Start(new ProcessStartInfo("steam://open/main") { UseShellExecute = true });
                for (int i = 0; i < 40 && !SteamUp(); i++) await Task.Delay(1000);
                await Task.Delay(6000);   // let Steam sign in and settle
            }
            Tell("Starting " + g.Title + "...");
            Process.Start(new ProcessStartInfo("steam://rungameid/" + g.AppId) { UseShellExecute = true });
            for (int sec = 2; sec <= 60; sec += 2)
            {
                await Task.Delay(2000);
                if (await Task.Run(() => IsRunning(g))) { Tell("Playing " + g.Title); return; }
                if (sec == 16) Tell("Still starting " + g.Title + "... Steam may be setting it up for the first time (can take a minute).");
                if (sec == 40) Tell("Steam may be waiting for you: look for a Steam window or message on another screen.");
            }
            Tell(g.Title + " did not open. Press Play to try again. If it keeps failing, start it once from Steam.");
        }
        catch (Exception e) { Tell("Could not start " + g.Title + ": " + e.Message); }
    }

    public static bool Launch(Game g)
    {
        Running = g;
        try
        {
            if (g.Source == "Ubisoft" && g.AppId != null) { Process.Start(new ProcessStartInfo("uplay://launch/" + g.AppId + "/0") { UseShellExecute = true }); return true; }
            if (g.Source == "Xbox" && g.AppId != null)
            {
                var parts = g.AppId.Split('|');
                var ps = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                ps.ArgumentList.Add("-NoProfile"); ps.ArgumentList.Add("-Command"); ps.ArgumentList.Add("(Get-AppxPackage -Name '" + parts[0].Replace("'", "") + "' | Select-Object -First 1).PackageFamilyName");
                using var p = Process.Start(ps)!; var pfn = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(8000);
                if (string.IsNullOrEmpty(pfn)) return false;
                Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + pfn + "!" + (parts.Length > 1 ? parts[1] : "Game")) { UseShellExecute = true });
                return true;
            }
            if (g.Source != null && g.Source.StartsWith("Emu:") && g.Folder != null)
            {
                var emu = EmuCatalog.All.FirstOrDefault(x => x.Id == g.Source.Substring(4));
                var exe = emu == null ? null : EmuCatalog.Find(emu);
                if (exe == null) { Tell((emu?.Name ?? "The emulator") + " is not installed yet. Get it on the Emulators tab (X downloads it)."); return false; }
                Process.Start(new ProcessStartInfo(exe, string.Format(EmuCatalog.Args(emu!.Id), g.Folder)) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) ?? "" });
                return true;
            }
            if (g.Exe != null) Process.Start(new ProcessStartInfo(g.Exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(g.Exe) ?? "" });
            else if (g.AppId != null) { _ = LaunchSteamAsync(g); return true; }
            else return false;
            return true;
        }
        catch (Exception e) { AppLog.Write("launch failed: " + e.Message); return false; }
    }
}
