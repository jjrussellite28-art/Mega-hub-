using System.Diagnostics;

namespace MegaHubPlus;

// Lists the graphics cards in this PC (from Windows) so the video player can use the one you pick.
public static class GpuInfo
{
    public static List<string>? Cards;
    static bool loading;

    public static void Load(Action done)
    {
        if (Cards != null || loading) return;
        loading = true;
        Task.Run(() =>
        {
            var l = new List<string>();
            try
            {
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(Get-CimInstance Win32_VideoController).Name\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi)!;
                var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(8000);
                foreach (var line in o.Split('\n')) { var n = line.Trim(); if (n.Length > 0 && !l.Contains(n)) l.Add(n); }
            }
            catch { }
            Cards = l; loading = false;
            Avalonia.Threading.Dispatcher.UIThread.Post(() => done());
        });
    }

    public static double MemoryMb() { try { return Process.GetCurrentProcess().WorkingSet64 / 1048576.0; } catch { return 0; } }

    // all of Mega Hub + plus the video player (mpv) and helper programs it started
    public static double PlayerMb()
    {
        double t = 0;
        try { foreach (var n in new[] { "mpv", "yt-dlp", "qjs" }) foreach (var p in Process.GetProcessesByName(n)) { t += p.WorkingSet64 / 1048576.0; p.Dispose(); } } catch { }
        return t;
    }
}
