namespace MegaHubPlus;

// One log file in %AppData%\MegaHubPlus\logs. Never throws.
public static class AppLog
{
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "logs");
    public static string FilePath => Path.Combine(Dir, "run.log");

    // raised when something in the Media tab, connections or player went wrong, so a "Save log" pill can appear

    public static void Write(string m)
    {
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
    public static string BuildReport(AppSettings s, int lines = 300)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mega Hub + log report  " + DateTime.Now);
        sb.AppendLine("Version: " + (System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?"));
        sb.AppendLine($"Connected: RealDebrid={!string.IsNullOrEmpty(s.RdToken)} TorBox={!string.IsNullOrEmpty(s.TbToken)} AllDebrid={!string.IsNullOrEmpty(s.AdToken)} Premiumize={!string.IsNullOrEmpty(s.PmToken)} PikPak={!string.IsNullOrEmpty(s.PpToken)} Easynews={Easynews.Ready(s)} Jellyfin={!string.IsNullOrEmpty(s.JfToken)} WebDAV={!string.IsNullOrEmpty(s.DavUrl)} IPTV={!string.IsNullOrEmpty(s.IptvUrl)} TMDB={!string.IsNullOrEmpty(s.TmdbKey)} Trakt={!string.IsNullOrEmpty(s.TraktToken)} Addons={s.Addons.Count}");
        sb.AppendLine("---");
        var txt = Tail(lines);
        txt = System.Text.RegularExpressions.Regex.Replace(txt, @"(?i)(apikey|api_key|access_token|token|password|pw|key)=[^&\s""]+", "$1=***");
        txt = System.Text.RegularExpressions.Regex.Replace(txt, @"(ghp_|github_pat_)[A-Za-z0-9_]+", "$1***");
        txt = System.Text.RegularExpressions.Regex.Replace(txt, @"(?i)(Bearer|Basic)\s+[A-Za-z0-9._\-+/=]+", "$1 ***");
        // also hide this PC's user name and profile folder, so a shared report holds nothing personal
        try
        {
            var prof = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(prof)) txt = txt.Replace(prof, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(Environment.UserName)) txt = txt.Replace(Environment.UserName, "USER", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(Environment.MachineName)) txt = txt.Replace(Environment.MachineName, "PC", StringComparison.OrdinalIgnoreCase);
        }
        catch { }
        sb.Append(txt);
        return sb.ToString();
    }

    public static string SaveReport(AppSettings s)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MegaHubPlus-log.txt");
        System.IO.File.WriteAllText(path, BuildReport(s));
        return path;
    }

    // opens a ready-filled GitHub issue in the browser; you only press "Submit new issue" (needs a free GitHub login)
    public static void OpenIssue(AppSettings s)
    {
        var body = BuildReport(s, 30);
        if (body.Length > 5000) body = body.Substring(body.Length - 5000);
        var url = "https://github.com/jjrussellite28-art/Mega-hub-/issues/new?title=" + Uri.EscapeDataString("Problem report") + "&body=" + Uri.EscapeDataString("What happened (please describe):\n\n\n```\n" + body + "\n```");
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }
}
