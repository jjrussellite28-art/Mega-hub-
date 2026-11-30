using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace MegaHubPlus;

// Your own backgrounds: a picture (png, jpg, webp) or a folder of frames (a Blender image sequence) that plays as a loop.
public static class Backdrops
{
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "backgrounds");
    static readonly string[] Exts = { ".png", ".jpg", ".jpeg", ".webp", ".bmp" };
    public static bool IsImage(string f) => Exts.Contains(Path.GetExtension(f).ToLowerInvariant());

    public static string? Current;   // file or folder name inside Dir; null = the colour theme
    public static int Fps = 24;

    public static void EnsureFolder()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var readme = Path.Combine(Dir, "README.txt");
            if (!File.Exists(readme))
                File.WriteAllText(readme,
                    "Put your own backgrounds here.\r\n\r\n" +
                    "- A picture (png, jpg, webp): 16:9, at least 1920x1080. It becomes a still background.\r\n" +
                    "- A folder of pictures named in order (frame_0001.png, frame_0002.png ...): it plays as a looping animation.\r\n" +
                    "  In Blender: Output Properties > Output > choose PNG or JPEG, render the animation, and put the folder here.\r\n" +
                    "  Keep it short (3 to 10 seconds) and 1920x1080 so it stays smooth.\r\n\r\n" +
                    "Then pick it in Mega Hub + > Settings > Appearance > Custom background.\r\n");
        }
        catch { }
    }

    // names for the picker: first entry means "no custom background"
    public static List<string> Names()
    {
        var l = new List<string>();
        try
        {
            EnsureFolder();
            foreach (var d in Directory.EnumerateDirectories(Dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                if (Directory.EnumerateFiles(d).Any(IsImage)) l.Add(Path.GetFileName(d));
            foreach (var f in Directory.EnumerateFiles(Dir).Where(IsImage).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                l.Add(Path.GetFileName(f));
        }
        catch { }
        return l;
    }

    public static bool IsFolder(string name) => Directory.Exists(Path.Combine(Dir, name));

    // the control that draws the chosen background, or null to use the colour theme
    public static Control? Build()
    {
        try
        {
            if (string.IsNullOrEmpty(Current)) return null;
            var full = Path.Combine(Dir, Current);
            Control? art = null;
            if (Directory.Exists(full))
            {
                var frames = Directory.EnumerateFiles(full).Where(IsImage).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
                if (frames.Length > 0) art = new AnimBackdrop(frames, Fps);
            }
            else if (File.Exists(full))
            {
                var brush = GameLibrary.ArtBrush(full, Stretch.UniformToFill);
                if (brush != null) art = new Border { Background = brush };
            }
            if (art == null) return null;
            var g = new Grid { IsHitTestVisible = false };
            g.Children.Add(art);
            g.Children.Add(new Border { Background = Ui.B("#55070D18") });   // a light shade so the text stays readable
            return g;
        }
        catch (Exception ex) { AppLog.Write("background: " + ex.Message); return null; }
    }
}

// Plays a folder of pictures in a loop. The next picture is loaded in the background so the screen never waits.
sealed class AnimBackdrop : Grid
{
    readonly string[] frames;
    readonly Image img = new() { Stretch = Stretch.UniformToFill };
    readonly DispatcherTimer timer;
    Task<Bitmap?>? next;
    int idx;
    Bitmap? shown;

    public AnimBackdrop(string[] frames, int fps)
    {
        this.frames = frames;
        Children.Add(img);
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / Math.Clamp(fps, 5, 60)) };
        timer.Tick += (_, _) => Step();
        AttachedToVisualTree += (_, _) => { idx = 0; Prefetch(); timer.Start(); };
        DetachedFromVisualTree += (_, _) => { timer.Stop(); img.Source = null; shown?.Dispose(); shown = null; next = null; };
    }

    void Prefetch()
    {
        var path = frames[idx % frames.Length];
        next = Task.Run<Bitmap?>(() =>
        {
            try { using var s = File.OpenRead(path); return Bitmap.DecodeToWidth(s, 1920); }
            catch { return null; }
        });
    }

    void Step()
    {
        if (next == null || !next.IsCompleted) return;   // not ready: keep the current picture, no stutter
        var bmp = next.Result;
        idx++;
        Prefetch();
        if (bmp == null) return;
        var old = shown;
        shown = bmp;
        img.Source = bmp;
        old?.Dispose();
    }
}
