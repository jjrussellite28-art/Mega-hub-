using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;

namespace MegaHubPlus;

// mpv (a free open-source video player) runs inside this window. Plays almost any file or link, with subtitles and upscaling shaders.
static class Mpv
{
    public static string Dir => Path.Combine(AppContext.BaseDirectory, "mpv");
    public static string Exe => Path.Combine(Dir, "mpv.exe");
    public static bool Available => File.Exists(Exe);
    public static string Shader(string name) => Path.Combine(Dir, "shaders", name);
}

class MpvHost : NativeControlHost
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);

    IntPtr child;
    Process? proc;
    NamedPipeClientStream? pipe;
    readonly string source, pipeName = "megahubplus-mpv-" + Environment.ProcessId;
    public Action<string>? Failed;
    public List<string> Extra = new();
    public volatile float Pos, Dur;
    public volatile int Chapters;
    CancellationTokenSource? pollCts;

    public MpvHost(string source) { this.source = source; }

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        child = CreateWindowEx(0, "static", "", 0x40000000 | 0x10000000 | 0x02000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        try
        {
            var psi = new ProcessStartInfo(Mpv.Exe)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Mpv.Dir,
            };
            foreach (var a in new[]
            {
                "--wid=" + child.ToInt64(), "--input-ipc-server=\\\\.\\pipe\\" + pipeName,
                "--no-osc", "--no-input-default-bindings", "--input-vo-keyboard=no", "--no-terminal", "--force-window=yes",
                "--keep-open=yes", "--hwdec=auto-safe", "--vo=gpu", "--sub-auto=fuzzy", "--slang=eng,en", "--osd-level=1", "--osd-font-size=38",
                "--demuxer-max-bytes=64MiB", "--demuxer-max-back-bytes=24MiB", "--resume-playback=yes", "--watch-later-directory=" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "watchlater"), "--volume=80",
            }) psi.ArgumentList.Add(a);
            if (source.Contains("youtube.com") || source.Contains("youtu.be"))
            {
                foreach (var a in YtDlp.MpvArgs()) psi.ArgumentList.Add(a);
                psi.ArgumentList.Add("--ytdl-format=bestvideo[height<=?" + YtDlp.Quality + "]+bestaudio/best");
            }
            else psi.ArgumentList.Add("--ytdl=no");
            foreach (var a in Extra) psi.ArgumentList.Add(a);
            psi.ArgumentList.Add("--"); psi.ArgumentList.Add(source);
            proc = Process.Start(psi);
            pollCts = new CancellationTokenSource(); var ct = pollCts.Token;
            _ = Task.Run(async () =>
            {
                await Task.Delay(4000);
                while (!ct.IsCancellationRequested)
                {
                    SendRaw("{\"command\":[\"get_property\",\"time-pos\"],\"request_id\":101}");
                    SendRaw("{\"command\":[\"get_property\",\"duration\"],\"request_id\":102}");
                    SendRaw("{\"command\":[\"get_property\",\"chapters\"],\"request_id\":103}");
                    try { await Task.Delay(1000, ct); } catch { break; }
                }
            });
        }
        catch (Exception ex) { AppLog.Write("mpv start: " + ex.Message); Failed?.Invoke("The player could not start."); }
        return new PlatformHandle(child, "HWND");
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        try { pollCts?.Cancel(); } catch { }
        Send("quit-watch-later");
        try { pipe?.Dispose(); } catch { }
        try { if (proc != null && !proc.WaitForExit(800)) proc.Kill(true); } catch { }
        proc = null;
        if (child != IntPtr.Zero) DestroyWindow(child);
        child = IntPtr.Zero;
    }

    // sends one mpv command, for example Send("cycle", "pause")
    public void Send(params string[] cmd)
    {
        _ = Task.Run(() =>
        {
            try
            {
                lock (this)
                {
                    if (pipe == null || !pipe.IsConnected)
                    {
                        pipe?.Dispose();
                        pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                        pipe.Connect(3000);
                        var pp = pipe; _ = Task.Run(() => ReadLoop(pp));
                    }
                    var json = "{\"command\":[" + string.Join(",", cmd.Select(c => System.Text.Json.JsonSerializer.Serialize(c))) + "]}\n";
                    var b = Encoding.UTF8.GetBytes(json);
                    pipe.Write(b, 0, b.Length); pipe.Flush();
                }
            }
            catch (Exception ex) { AppLog.Write("mpv ipc: " + ex.Message); }
        });
    }

    // sends a ready-made JSON line (used for position questions)
    void SendRaw(string json)
    {
        try
        {
            lock (this)
            {
                if (pipe == null || !pipe.IsConnected)
                {
                    pipe?.Dispose();
                    pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                    pipe.Connect(3000);
                    var pp = pipe; _ = Task.Run(() => ReadLoop(pp));
                }
                var b = Encoding.UTF8.GetBytes(json + "\n");
                pipe.Write(b, 0, b.Length); pipe.Flush();
            }
        }
        catch (Exception ex) { AppLog.Write("mpv ipc: " + ex.Message); }
    }

    async Task ReadLoop(NamedPipeClientStream p)
    {
        try
        {
            using var rd = new StreamReader(p, Encoding.UTF8, false, 4096, true);
            string? line;
            while ((line = await rd.ReadLineAsync()) != null)
            {
                if (!line.Contains("request_id")) continue;
                using var d = System.Text.Json.JsonDocument.Parse(line);
                var r = d.RootElement;
                if (!r.TryGetProperty("request_id", out var rid) || !r.TryGetProperty("data", out var dt) || dt.ValueKind != System.Text.Json.JsonValueKind.Number) continue;
                if (rid.GetInt32() == 101) Pos = (float)dt.GetDouble(); else if (rid.GetInt32() == 102) Dur = (float)dt.GetDouble(); else if (rid.GetInt32() == 103) Chapters = (int)dt.GetDouble();
            }
        }
        catch { }
    }
}

// Pad: A pause, D-pad left/right jump 10 s, up/down volume, LB/RB jump a minute, X upscaling, Y subtitles, Start audio track, B close.
public class PlayerView : Grid, IKeyHandler
{
    public static List<string> PendingSubs = new();
    public static List<string> PendingArgs = new();
    // set by the title page: (settings, type, id) so Trakt hears start and stop with real progress
    public static (AppSettings s, string type, string id)? PendingScrobble;
    (AppSettings s, string type, string id)? scrobble;
    void Stop()
    {
        if (scrobble == null) return;
        var sc = scrobble.Value; scrobble = null;
        double pct = host.Dur > 1 ? Math.Clamp(host.Pos * 100.0 / host.Dur, 0, 100) : 0;
        _ = Trakt.Scrobble(sc.s, "stop", sc.type, sc.id, pct);
    }
    readonly MpvHost host;
    readonly Action close;
    readonly StackPanel box = new() { IsVisible = false };
    readonly TextBox text = new() { FontSize = 18, Watermark = "Paste a subtitle file path or web address, then Done", Margin = new Thickness(0, 6, 0, 0) };
    OskPanel? osk;
    int up, lastUp = 1;
    Avalonia.Controls.Shapes.Ellipse dot = null!;
    // round light by the clock: filled = upscaling on, empty = off
    void PaintDot() { dot.Fill = up > 0 ? Ui.B("#4CD964") : Ui.B("#00000000"); dot.Stroke = Ui.B(up > 0 ? "#4CD964" : "#99FFFFFF"); }
    // X: flip upscaling on and off to compare (keeps the last style); U on a keyboard changes the style
    void Toggle() { if (up > 0) { lastUp = up; Apply(0); } else Apply(lastUp); }

    public PlayerView(AppSettings s, string source, string name, Action close, HintBar hints)
    {
        this.close = close;
        Background = Ui.B("#000000");
        RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto");
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(18, 8) };
        var t = Ui.Text(name, 18, true); t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis; top.Children.Add(t);
        var clock = Ui.Clock(); clock.FontSize = 16;
        dot = new Avalonia.Controls.Shapes.Ellipse { Width = 16, Height = 16, StrokeThickness = 2, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        var right = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };
        right.Children.Add(dot); right.Children.Add(clock);
        Grid.SetColumn(right, 1); top.Children.Add(right); PaintDot();
        Children.Add(top);
        box.Margin = new Thickness(18, 0); box.Children.Add(text);
        Grid.SetRow(box, 1); Children.Add(box);
        text.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Commit(); }
            else if (e.Key == Key.Escape) { e.Handled = true; CloseBox(); }
        };
        scrobble = PendingScrobble; PendingScrobble = null;
        if (scrobble != null) _ = Trakt.Scrobble(scrobble.Value.s, "start", scrobble.Value.type, scrobble.Value.id, 0);
        var subs = PendingSubs; PendingSubs = new();
        host = new MpvHost(source) { Extra = PendingArgs }; PendingArgs = new();
        if (!string.IsNullOrEmpty(s.GpuName)) host.Extra.Add("--d3d11-adapter=" + s.GpuName);
        if (subs.Count > 0) _ = Task.Run(async () => { await Task.Delay(3500); foreach (var u in subs) host.Send("sub-add", u, "auto"); });
        Grid.SetRow(host, 2); Children.Add(host);
        // seek bar and time under the video (updates once a second)
        var bar = new ProgressBar { Minimum = 0, Maximum = 1, Height = 6, Margin = new Thickness(18, 8, 18, 2) };
        var clockText = Ui.Text("", 14, false, "#CCFFFFFF"); clockText.Margin = new Thickness(18, 0, 18, 8);
        var bottom = new StackPanel(); bottom.Children.Add(bar); bottom.Children.Add(clockText);
        Grid.SetRow(bottom, 3); Children.Add(bottom);
        static string Fmt(double x) { var ts = TimeSpan.FromSeconds(Math.Max(0, x)); return ts.TotalHours >= 1 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss"); }
        var ui = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        ui.Tick += (_, _) => { if (host.Dur > 1) { bar.Maximum = host.Dur; bar.Value = host.Pos; clockText.Text = Fmt(host.Pos) + " / " + Fmt(host.Dur) + (host.Chapters > 1 ? "   ·   " + host.Chapters + " chapters" : ""); } };
        ui.Start(); DetachedFromVisualTree += (_, _) => ui.Stop();
        // SponsorBlock: skip sponsor / self-promo parts of YouTube videos
        var vid = s.SponsorSkip ? SponsorBlock.VideoId(source) : null;
        if (vid != null)
        {
            var segs = new List<(double start, double end)>();
            _ = Task.Run(async () => { segs = await SponsorBlock.Segments(vid); });
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            tm.Tick += (_, _) =>
            {
                double p = host.Pos;
                foreach (var g in segs.ToList()) if (p >= g.start && p < g.end - 0.5) { host.Send("seek", g.end.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), "absolute"); Say("Skipped a sponsor part"); break; }
            };
            tm.Start();
            DetachedFromVisualTree += (_, _) => tm.Stop();
        }
        hints.Set(("A", "Enter", "Pause"), ("X", "X", "Upscaling on/off"), ("Y", "Y", "Subtitles"), ("≡", "S", "Audio"), ("LB", "PageUp", "Back 1 min / chapter"), ("RB", "PageDown", "Forward 1 min / chapter"), ("B", "Esc", "Close"));
    }

    void Say(string m) => host.Send("show-text", m, "2500");

    void Upscale() => Apply((up + 1) % 4);

    void Apply(int mode)
    {
        up = mode; PaintDot();
        if (up == 0) { host.Send("set", "glsl-shaders", ""); host.Send("set", "scale", "bilinear"); host.Send("set", "cscale", "bilinear"); Say("Upscaling: Off"); return; }
        if (up == 1)
        {
            host.Send("set", "scale", "ewa_lanczossharp"); host.Send("set", "cscale", "ewa_lanczossharp");
            Say("Upscaling: Sharp (better scaling)"); return;
        }
        if (up == 3)
        {
            var fx = Mpv.Shader("FSRCNNX_x2_8-0-4-1.glsl");
            if (!File.Exists(fx)) { up = 0; Say("Upscaling files are not installed"); return; }
            host.Send("set", "glsl-shaders", fx); Say("Upscaling: Smart for movies and shows (FSRCNNX)"); return;
        }
        var names = new[] { "Anime4K_Clamp_Highlights.glsl", "Anime4K_Restore_CNN_VL.glsl", "Anime4K_Upscale_CNN_x2_VL.glsl", "Anime4K_AutoDownscalePre_x2.glsl", "Anime4K_AutoDownscalePre_x4.glsl", "Anime4K_Upscale_CNN_x2_M.glsl" };
        var paths = names.Select(Mpv.Shader).Where(File.Exists).ToArray();
        if (paths.Length == 0) { up = 0; Say("Upscaling files are not installed"); return; }
        host.Send("set", "glsl-shaders", string.Join(";", paths)); Say("Upscaling: Smart for anime (Anime4K, needs a strong GPU)");
    }

    void OpenBox()
    {
        box.IsVisible = true; text.Text = "";
        box.Children.Remove(osk!);
        osk = new OskPanel(text, Commit, CloseBox);
        box.Children.Add(osk);
        Dispatcher.UIThread.Post(() => text.Focus());
    }

    void CloseBox() { box.IsVisible = false; osk = null; }

    void Commit()
    {
        var p = (text.Text ?? "").Trim().Trim('"'); CloseBox();
        if (p.Length == 0) return;
        host.Send("sub-add", p, "select"); Say("Subtitles added");
    }

    public void OnKey(Key key)
    {
        if (box.IsVisible) { osk?.OnKey(key); return; }
        switch (key)
        {
            case Key.Enter: case Key.Space: host.Send("cycle", "pause"); break;
            case Key.Left: host.Send("seek", "-10"); break;
            case Key.Right: host.Send("seek", "10"); break;
            case Key.PageUp: if (host.Chapters > 1) { host.Send("add", "chapter", "-1"); Say("Previous chapter"); } else host.Send("seek", "-60"); break;
            case Key.PageDown: if (host.Chapters > 1) { host.Send("add", "chapter", "1"); Say("Next chapter"); } else host.Send("seek", "60"); break;
            case Key.Up: host.Send("add", "volume", "5"); break;
            case Key.Down: host.Send("add", "volume", "-5"); break;
            case Key.X: Toggle(); break;
            case Key.U: Upscale(); break;
            case Key.Y: host.Send("cycle", "sub"); break;
            case Key.S: host.Send("cycle", "audio"); break;
            case Key.L: OpenBox(); break;
            case Key.M: host.Send("cycle", "mute"); break;
            case Key.Escape: case Key.Back: Stop(); close(); break;
        }
    }
}
