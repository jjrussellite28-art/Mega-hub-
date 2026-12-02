using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Threading;

namespace MegaHubPlus;

// Small menu sounds (made in memory, nothing to download) and background music from your own folder.
public static class Sfx
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern bool PlaySound(byte[]? data, IntPtr mod, uint flags);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int mciSendString(string cmd, StringBuilder? ret, int len, IntPtr cb);

    public static bool On = true;
    static byte[]? move, pick, back, ding;

    public static string MusicDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "music");

    static byte[] Tone(double f1, double f2, int ms, double vol)
    {
        int rate = 22050, n = rate * ms / 1000;
        var d = new byte[44 + n * 2];
        void W(int o, string s) { for (int i = 0; i < s.Length; i++) d[o + i] = (byte)s[i]; }
        void I(int o, int v) { d[o] = (byte)v; d[o + 1] = (byte)(v >> 8); d[o + 2] = (byte)(v >> 16); d[o + 3] = (byte)(v >> 24); }
        W(0, "RIFF"); I(4, 36 + n * 2); W(8, "WAVEfmt "); I(16, 16); d[20] = 1; d[22] = 1; I(24, rate); I(28, rate * 2); d[32] = 2; d[34] = 16; W(36, "data"); I(40, n * 2);
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / n, f = f1 + (f2 - f1) * t;
            ph += 2 * Math.PI * f / rate;
            double env = Math.Min(1, i / 120.0) * (1 - t);
            short s = (short)(Math.Sin(ph) * env * vol * 32000);
            d[44 + i * 2] = (byte)s; d[45 + i * 2] = (byte)(s >> 8);
        }
        return d;
    }

    static void Play(ref byte[]? cache, double a, double b, int ms, double vol)
    {
        if (!On || !OperatingSystem.IsWindows()) return;
        try { cache ??= Tone(a, b, ms, vol); PlaySound(cache, IntPtr.Zero, 0x4 | 0x1 | 0x2000); } catch { }   // memory | async | no stop
    }

    public static void Move() => Play(ref move, 900, 1000, 45, 0.22);
    public static void Pick() => Play(ref pick, 600, 1100, 110, 0.3);
    public static void Ding() => Play(ref ding, 1200, 1800, 220, 0.35);
    public static void Back() => Play(ref back, 800, 450, 100, 0.25);

    public static void ForKey(Avalonia.Input.Key k)
    {
        if (k is Avalonia.Input.Key.Left or Avalonia.Input.Key.Right or Avalonia.Input.Key.Up or Avalonia.Input.Key.Down) Move();
        else if (k is Avalonia.Input.Key.Enter or Avalonia.Input.Key.Space) Pick();
        else if (k is Avalonia.Input.Key.Escape) Back();
    }

    // ---- music
    static DispatcherTimer? timer;
    static List<string> files = new();
    static int idx;
    static bool playing;

    public static void MusicStart(bool musicOn)
    {
        if (!OperatingSystem.IsWindows()) return;
        MusicStop();
        if (!musicOn) return;
        try
        {
            Directory.CreateDirectory(MusicDir);
            files = Directory.EnumerateFiles(MusicDir).Where(f => f.EndsWith(".mp3", true, null) || f.EndsWith(".wav", true, null) || f.EndsWith(".wma", true, null) || f.EndsWith(".m4a", true, null)).OrderBy(f => f).ToList();
            if (files.Count == 0) return;
            idx = 0; Next();
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) =>
            {
                var sb = new StringBuilder(64);
                mciSendString("status mhp mode", sb, 64, IntPtr.Zero);
                if (playing && sb.ToString() != "playing") Next();
            };
            timer.Start();
        }
        catch (Exception ex) { AppLog.Write("music: " + ex.Message); }
    }

    static void Next()
    {
        mciSendString("close mhp", null, 0, IntPtr.Zero);
        var f = files[idx % files.Count]; idx++;
        mciSendString("open \"" + f + "\" alias mhp", null, 0, IntPtr.Zero);
        mciSendString("setaudio mhp volume to 350", null, 0, IntPtr.Zero);
        mciSendString("play mhp", null, 0, IntPtr.Zero);
        playing = true;
    }

    public static void MusicStop()
    {
        timer?.Stop(); timer = null; playing = false;
        try { mciSendString("close mhp", null, 0, IntPtr.Zero); } catch { }
    }
}
