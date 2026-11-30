namespace MegaHubPlus;

// One log file in %AppData%\MegaHubPlus\logs. Never throws.
public static class AppLog
{
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "logs");
    public static string FilePath => Path.Combine(Dir, "run.log");

    // raised when something in the Media tab, connections or player went wrong, so a "Save log" pill can appear
    public static event Action? ProblemRaised;
    public static bool HasProblem;
    static readonly string[] ProblemPrefixes = { "pikpak", "debrid", "jellyfin", "webdav", "iptv", "trakt", "yt", "mpv", "easynews", "music", "tmdb", "addon", "stremio" };

    public static void Write(string m)
    {
        if (ProblemPrefixes.Any(p => m.StartsWith(p, StringComparison.OrdinalIgnoreCase))) { HasProblem = true; try { ProblemRaised?.Invoke(); } catch { } }
        try
        {
            Directory.CreateDirectory(Dir);
            var f = FilePath;
            if (System.IO.File.Exists(f) && new FileInfo(f).Length > 1_000_000) System.IO.File.Move(f, f + ".old", true);
            System.IO.File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + m + "\n");
        }
        catch { }
    }

    public static string Tail(int lines = 200)
    {
        try { return string.Join("\n", System.IO.File.ReadAllLines(FilePath).TakeLast(lines)); }
        catch { return ""; }
    }

    // a safe copy for sending: secrets removed, plus which things are connected (yes/no only)
    public static string SaveReport(AppSettings s)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mega Hub + log report  " + DateTime.Now);
        sb.AppendLine("Version: " + (System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?"));
        sb.AppendLine($"Connected: RealDebrid={!string.IsNullOrEmpty(s.RdToken)} TorBox={!string.IsNullOrEmpty(s.TbToken)} AllDebrid={!string.IsNullOrEmpty(s.AdToken)} Premiumize={!string.IsNullOrEmpty(s.PmToken)} PikPak={!string.IsNullOrEmpty(s.PpToken)} Easynews={Easynews.Ready(s)} Jellyfin={!string.IsNullOrEmpty(s.JfToken)} WebDAV={!string.IsNullOrEmpty(s.DavUrl)} IPTV={!string.IsNullOrEmpty(s.IptvUrl)} TMDB={!string.IsNullOrEmpty(s.TmdbKey)} Trakt={!string.IsNullOrEmpty(s.TraktToken)} Addons={s.Addons.Count}");
        sb.AppendLine("---");
        var txt = Tail(300);
        txt = System.Text.RegularExpressions.Regex.Replace(txt, @"(?i)(apikey|api_key|access_token|token|password|pw|key)=[^&\s""]+", "$1=***");
        txt = System.Text.RegularExpressions.Regex.Replace(txt, @"(?i)(Bearer|Basic)\s+[A-Za-z0-9._\-+/=]+", "$1 ***");
        sb.Append(txt);
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MegaHubPlus-log.txt");
        System.IO.File.WriteAllText(path, sb.ToString());
        HasProblem = false;
        return path;
    }
}
