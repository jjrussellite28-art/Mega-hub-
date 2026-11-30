using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Media tab: streaming sites (open in the built-in browser) and your own video/music files.
public class MediaView : Grid, IKeyHandler
{
    const double TileW = 250, TileH = 84, Gap = 14;
    readonly Action back;
    readonly Action<string> open;
    readonly WrapPanel wrap = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
    readonly TextBlock title = Ui.Text("Media", 30, true);
    readonly TextBlock sub = Ui.Text("", 15, false, "#AAFFFFFF");
    readonly List<(string name, string note, string glyph, string target)> items = new();
    readonly List<Border> cards = new();
    int sel;
    bool inFiles;

    static readonly string[] Exts = { ".mp4", ".webm", ".m4v", ".mov", ".mp3", ".wav", ".ogg", ".m4a", ".flac", ".aac" };

    static readonly (string, string, string)[] Sites =
    {
        ("YouTube", "Videos", "https://www.youtube.com/tv"),
        ("Twitch", "Live streams", "https://www.twitch.tv"),
        ("Netflix", "Sign in with your account", "https://www.netflix.com"),
        ("Disney+", "Sign in with your account", "https://www.disneyplus.com"),
        ("Prime Video", "Sign in with your account", "https://www.primevideo.com"),
        ("Spotify", "Music", "https://open.spotify.com"),
        ("Pluto TV", "Free live TV", "https://pluto.tv"),
        ("Tubi", "Free movies", "https://tubitv.com"),
    };

    public static string Folder
    {
        get
        {
            var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "media");
            try { Directory.CreateDirectory(p); } catch { }
            return p;
        }
    }

    public MediaView(AppSettings s, Action back, Action<string> open, HintBar hints)
    {
        this.back = back; this.open = open;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        title.Margin = new Thickness(0, 22, 0, 4);
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);
        var sc = new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(sc, 2); page.Children.Add(sc);
        Children.Add(page);
        hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back"));
        ShowMain();
    }

    void ShowMain()
    {
        inFiles = false; title.Text = "Media"; sub.Text = "Streaming and your own files.";
        items.Clear();
        items.Add(("My files", "Videos and music on this PC", "", "files"));
        foreach (var (n, note, url) in Sites) items.Add((n, note, "", url));
        Build(0);
    }

    void ShowFiles()
    {
        inFiles = true; title.Text = "My files"; sub.Text = "Videos and Music folders, plus " + Folder;
        items.Clear();
        var dirs = new[] { Folder, Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), Environment.GetFolderPath(Environment.SpecialFolder.MyMusic) };
        foreach (var d in dirs.Distinct())
        {
            if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories).Take(400))
                    if (Exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                        items.Add((Path.GetFileNameWithoutExtension(f), Path.GetExtension(f).TrimStart('.').ToUpperInvariant(), "", new Uri(f).AbsoluteUri));
            }
            catch (Exception ex) { AppLog.Write("media scan: " + ex.Message); }
        }
        if (items.Count == 0) sub.Text = "No files yet. Put MP4, WebM, MP3 or similar files in " + Folder;
        Build(0);
    }

    void Build(int start)
    {
        wrap.Children.Clear(); cards.Clear(); sel = start;
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var it = items[i];
            var badge = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), Child = PlusParts.Glyph(it.glyph, 24) };
            var name = Ui.Text(it.name, 17, true); name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = 150;
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            text.Children.Add(name);
            var note = Ui.Text(it.note, 12, false, "#99FFFFFF"); note.TextTrimming = TextTrimming.CharacterEllipsis; note.MaxWidth = 150; text.Children.Add(note);
            var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(badge); row.Children.Add(text);
            var card = new Border { Width = TileW, Height = TileH, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(14, 0), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
            cards.Add(card); wrap.Children.Add(card);
        }
        Paint();
    }

    void Choose()
    {
        if (sel < 0 || sel >= items.Count) return;
        var t = items[sel].target;
        if (t == "files") ShowFiles(); else open(t);
    }

    int Cols => Math.Max(1, (int)((Bounds.Width - 128 + Gap) / (TileW + Gap)));

    void Paint()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == sel;
            cards[i].Background = Ui.B(on ? "#F01B3350" : "#CC101C30");
            cards[i].BorderBrush = Ui.B(on ? "#69B8FF" : "#33FFFFFF");
        }
        if (sel >= 0 && sel < cards.Count) cards[sel].BringIntoView();
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { if (inFiles) ShowMain(); else back(); return; }
        int n = items.Count; if (n == 0) return;
        int c = Cols;
        if (key == Key.Right && sel < n - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(n - 1, sel + c);
        else if (key == Key.Up) sel = Math.Max(0, sel - c);
        else if (key == Key.Enter || key == Key.Space) { Choose(); return; }
        else return;
        Paint();
    }
}
