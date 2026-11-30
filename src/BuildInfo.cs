using System.Reflection;

namespace MegaHubPlus;

// Which build is running, so you can tell whether Update worked.
public static class BuildInfo
{
    static string Raw => Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
    public static string Version => Raw.Split('+')[0];
    public static string Commit { get { var p = Raw.Split('+'); return p.Length > 1 && p[1].Length >= 7 ? p[1].Substring(0, 7) : "unknown"; } }
    public static string Installed
    {
        get
        {
            try { var f = Environment.ProcessPath; return f != null ? File.GetLastWriteTime(f).ToString("MMM d, yyyy h:mm tt") : "unknown"; }
            catch { return "unknown"; }
        }
    }
    public static string WebEngine()
    {
        try { return Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "Not installed"; }
        catch { return "Not installed"; }
    }
}
