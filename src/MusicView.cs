using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Path = System.IO.Path;
using Shape = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Music tab: a spinning disc, your own music files and YouTube Music (audio only). The music keeps playing when you leave this screen.
public class MusicView : Grid, IKeyHandler, ITopAware
{
    record Row(string Title, string Sub, string? Src, string? Url, string? Thumb = null);
    static readonly string[] Exts = { ".mp3", ".flac", ".wav", ".ogg", ".m4a", ".aac", ".opus", ".wma" };
    static readonly string[] Modes = { "My music", "YouTube Music", "More" };

    readonly Action back;
    readonly Action<string> web;
    readonly HintBar hints;
    readonly StackPanel list = new() { Spacing = 6 };
    readonly ScrollViewer scroll;
    readonly TextBlock modeText = Ui.Text("", 20, true);
    readonly TextBlock note = Ui.Text("", 15, false, "#FFD0A0");
    readonly TextBlock nowTitle = Ui.Text("Nothing playing", 22, true);
    readonly TextBlock nowSub = Ui.Text("Pick a song and press A", 14, false, "#AAFFFFFF");
    readonly Border bar = new() { Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.B("#70EDDF"), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
    readonly Border barBack = new() { Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.B("#33FFFFFF"), Width = 440 };
    readonly Grid disc = new() { Width = 300, Height = 300 };   // old disc, no longer shown
    readonly RecordPlayer rp = new();
    readonly TextBlock statusIcon = Ui.Text("\u25A0", 16, true, "#70EDDF");
    readonly TextBlock statusText = Ui.Text("Ready", 15, true, "#FFF0D7");
    bool hadPlayed;
    readonly SearchPanel search = new();
    readonly DispatcherTimer spin = new() { Interval = TimeSpan.FromMilliseconds(40) };
    readonly DispatcherTimer poll = new() { Interval = TimeSpan.FromSeconds(1) };
    List<Row> local = new(), yt = new();
    List<Row> rows = new();
    readonly List<Border> cards = new();
    int mode, sel;
    double angle;
    bool playing, busy;
    static string lastQuery = "";
    static List<Row>? ytCache;

    public MusicView(AppSettings s, Action back, Action<string> web, HintBar hints)
    {
        this.back = back; this.web = web; this.hints = hints;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("560,*"), Margin = new Thickness(0, 14, 0, 0) };
        Grid.SetRow(body, 1); page.Children.Add(body);

        // left: the disc
        var left = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Left };
        left.Children.Add(rp);
        var statePill = new Border { HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(16, 8), CornerRadius = new CornerRadius(11), Background = Ui.B("#162535"), BorderBrush = Ui.B("#36515D"), BorderThickness = new Thickness(1), Margin = new Thickness(6, 0, 0, 0) };
        var pl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 }; pl.Children.Add(statusIcon); pl.Children.Add(statusText); statePill.Child = pl;
        left.Children.Add(statePill);
        nowTitle.TextTrimming = TextTrimming.CharacterEllipsis; nowTitle.MaxWidth = 520;
        nowSub.TextTrimming = TextTrimming.CharacterEllipsis; nowSub.MaxWidth = 520;
        left.Children.Add(nowTitle); left.Children.Add(nowSub);
        var barHost = new Grid { Width = 440, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        barHost.Children.Add(barBack); barHost.Children.Add(bar);
        left.Children.Add(barHost);
        Grid.SetColumn(left, 0); body.Children.Add(left);

        // right: sources and songs
        var right = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*") };
        right.Children.Add(modeText);
        note.Margin = new Thickness(0, 2, 0, 0); Grid.SetRow(note, 1); right.Children.Add(note);
        search.Margin = new Thickness(0, 8, 0, 0); search.Box.Watermark = "Search YouTube Music, then choose Done";
        search.Closed = () => { SetHints(); var q = search.Box.Text?.Trim() ?? ""; search.Box.Text = ""; if (q.Length > 0) _ = Search(q); };
        // a search bar that is always visible; Y or a click opens the keyboard
        var pill = new Border { Margin = new Thickness(0, 8, 0, 0), Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(22), Background = Ui.B("#22FFFFFF"), BorderBrush = Ui.B("#55FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 420, Cursor = new Cursor(StandardCursorType.Hand),
            Child = Ui.Text("\uD83D\uDD0D  Search YouTube Music      (press Y)", 17, false, "#CCFFFFFF") };
        pill.PointerPressed += (_, e) => { OpenSearch(); e.Handled = true; };
        search.PropertyChanged += (_, e) => { if (e.Property == Visual.IsVisibleProperty) pill.IsVisible = !search.IsVisible; };
        Grid.SetRow(pill, 2); right.Children.Add(pill);
        Grid.SetRow(search, 2); right.Children.Add(search);
        scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, Margin = new Thickness(0, 10, 0, 0) };
        Grid.SetRow(scroll, 3); right.Children.Add(scroll);
        Grid.SetColumn(right, 1); body.Children.Add(right);
        Children.Add(page);

        spin.Tick += (_, _) => { if (playing) { angle = (angle + 2.2) % 360; disc.RenderTransform = new RotateTransform(angle); } };
        poll.Tick += (_, _) => _ = Refresh();
        AttachedToVisualTree += (_, _) => { spin.Start(); poll.Start(); };
        DetachedFromVisualTree += (_, _) => { spin.Stop(); poll.Stop(); };
        disc.RenderTransformOrigin = RelativePoint.Center;

        if (ytCache != null) yt = ytCache;
        SetMode(0);
        SetHints();
        _ = Refresh();
    }

    void BuildDisc()
    {
        var vinyl = new Ellipse { Width = 300, Height = 300, Fill = new RadialGradientBrush { GradientStops = { new GradientStop(Color.Parse("#2B2F3B"), 0), new GradientStop(Color.Parse("#0C0E14"), 1) } } };
        disc.Children.Add(vinyl);
        foreach (var d in new[] { 270, 240, 210, 180 })
            disc.Children.Add(new Ellipse { Width = d, Height = d, Stroke = Ui.B("#22FFFFFF"), StrokeThickness = 1 });
        // a bright sweep so the spin can be seen
        disc.Children.Add(new Shape { Data = Geometry.Parse("M 150,150 L 150,6 A 144,144 0 0 1 260,60 Z"), Fill = Ui.B("#14FFFFFF") });
        disc.Children.Add(new Shape { Data = Geometry.Parse("M 150,150 L 150,294 A 144,144 0 0 1 40,240 Z"), Fill = Ui.B("#14FFFFFF") });
        disc.Children.Add(new Ellipse { Width = 110, Height = 110, Fill = Ui.Grad("#2E7BD6", "#6A3FD0") });
        disc.Children.Add(new Ellipse { Width = 12, Height = 8, Fill = Ui.B("#FFFFFF"), Margin = new Thickness(0, 0, 0, 60), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        disc.Children.Add(new Ellipse { Width = 22, Height = 22, Fill = Ui.B("#07111E") });
    }

    void SetHints() => hints.Set(("A", "Enter", "Play"), ("X", "X", "Pause"), ("Y", "Y", "Search"), ("LB", "PageUp", "Previous"), ("RB", "PageDown", "Next"), ("≡", "S", "Stop"), ("B", "Esc", "Back"));

    void SetMode(int m)
    {
        mode = ((m % 3) + 3) % 3;
        modeText.Text = "‹  " + Modes[mode] + "  ›";
        note.Text = "";
        if (mode == 0)
        {
            if (local.Count == 0) local = ScanLocal();
            rows = local;
            if (rows.Count == 0) note.Text = "No music yet. Put songs in your Music folder or in " + Sfx.MusicDir;
        }
        else if (mode == 1)
        {
            rows = yt;
            note.Text = !YtDlp.Available ? "The YouTube part is not installed in this build." : rows.Count == 0 ? "Press Y to search. Only the sound plays, no video." : "";
        }
        else
        {
            rows = new List<Row>
            {
                new("YouTube Music website", "Opens in the built-in browser", null, "https://music.youtube.com"),
                new("Spotify", "Opens in the built-in browser. Sign in there", null, "https://open.spotify.com"),
                new("Pandora", "Opens in the built-in browser. Sign in there", null, "https://www.pandora.com"),
            };
        }
        Build();
    }

    static List<Row> ScanLocal()
    {
        var res = new List<Row>();
        var dirs = new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), Sfx.MusicDir };
        foreach (var d in dirs.Where(x => !string.IsNullOrEmpty(x) && Directory.Exists(x)).Distinct())
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories).Take(800))
                    if (Exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                        res.Add(new Row(Path.GetFileNameWithoutExtension(f), Path.GetFileName(Path.GetDirectoryName(f) ?? ""), f, null));
            }
            catch (Exception ex) { AppLog.Write("music scan: " + ex.Message); }
        }
        return res.OrderBy(r => r.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }

    // "by <artist>", marked official when it is an artist / Topic / VEVO channel, and tagged when it looks like a remix, cover or live version
    static string Who(YtItem i)
    {
        var ch = i.Channel ?? "";
        bool official = ch.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) || ch.EndsWith("VEVO", StringComparison.OrdinalIgnoreCase);
        var artist = ch.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ? ch.Substring(0, ch.Length - 8) : ch;
        var t = (i.Title ?? "").ToLowerInvariant();
        string? tag = t.Contains("cover") ? "cover" : t.Contains("remix") ? "remix" : t.Contains("karaoke") ? "karaoke" : t.Contains("slowed") || t.Contains("sped up") || t.Contains("nightcore") ? "edit" : t.Contains("live") ? "live" : null;
        return "by " + artist + (official ? "  ·  official" : "") + (tag != null ? "  ·  " + tag : "");
    }

    async Task Search(string q)
    {
        if (busy) return;
        busy = true; lastQuery = q;
        Dispatcher.UIThread.Post(() => { mode = 1; modeText.Text = "‹  " + Modes[1] + "  ›"; note.Text = "Searching..."; });
        var items = await YtDlp.Search(q, 25, true);
        busy = false;
        yt = items.Select(i => new Row(i.Title, Who(i) + (i.Length.Length > 0 ? "  ·  " + i.Length : ""), i.Url, null, i.Thumb)).ToList();
        ytCache = yt;
        Dispatcher.UIThread.Post(() => { rows = yt; note.Text = yt.Count == 0 ? "Nothing found, or the search could not run." : ""; Build(); });
    }

    void Build()
    {
        list.Children.Clear(); cards.Clear(); sel = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            int idx = i; var r = rows[i];
            var t = Ui.Text(r.Title, 17, true); t.TextTrimming = TextTrimming.CharacterEllipsis;
            var st = Ui.Text(r.Sub, 12, false, "#99FFFFFF"); st.TextTrimming = TextTrimming.CharacterEllipsis;
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; sp.Children.Add(t); sp.Children.Add(st);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
            if (r.Thumb != null)
            {
                var pic = new Image { Width = 76, Height = 46, Stretch = Stretch.UniformToFill };
                line.Children.Add(new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center, Child = pic });
                _ = PickView.LoadImage(r.Thumb, pic, 160);
            }
            line.Children.Add(sp);
            var card = new Border { Height = 64, Padding = new Thickness(16, 0), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = line, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
            cards.Add(card); list.Children.Add(card);
        }
        Paint();
    }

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

    void Choose()
    {
        if (sel < 0 || sel >= rows.Count) return;
        var r = rows[sel];
        if (r.Url != null) { web(r.Url); return; }
        var q = rows.Where(x => x.Src != null).Select(x => (x.Title, x.Src!)).ToList();
        int start = q.FindIndex(x => x.Item2 == r.Src);
        MusicPlayer.PlayList(q, Math.Max(0, start));
        nowTitle.Text = r.Title; nowSub.Text = r.Sub; playing = true; hadPlayed = true; SetState(RpState.Playing);
    }

    async Task Refresh()
    {
        var st = await Task.Run(MusicPlayer.Poll);
        Dispatcher.UIThread.Post(() =>
        {
            if (st == null || st.Idle || MusicPlayer.Queue.Count == 0) { playing = false; bar.Width = 0; SetState(hadPlayed ? RpState.Stopped : RpState.Ready); if (MusicPlayer.Queue.Count == 0) { nowTitle.Text = "Nothing playing"; nowSub.Text = "Pick a song and press A"; } return; }
            playing = !st.Paused;
            var q = MusicPlayer.Queue; var i = Math.Clamp(st.Index, 0, q.Count - 1);
            nowTitle.Text = q[i].Title;
            nowSub.Text = st.Paused ? "Paused" : "Playing";
            bar.Width = st.Dur > 0 ? Math.Min(440, 440 * st.Pos / st.Dur) : 0;
            rp.Progress = st.Dur > 0 ? Math.Clamp(st.Pos / st.Dur, 0, 1) : 0; hadPlayed = true;
            SetState(st.Paused ? RpState.Paused : RpState.Playing);
        });
    }

    public bool AtTop => !search.IsOpen && sel == 0;

    public void OnKey(Key key)
    {
        if (search.IsOpen) { search.OnKey(key); return; }
        switch (key)
        {
            case Key.Escape: case Key.Back: back(); return;
            case Key.Left: SetMode(mode - 1); return;
            case Key.Right: SetMode(mode + 1); return;
            case Key.Up: if (sel > 0) { sel--; Paint(); } return;
            case Key.Down: if (sel < rows.Count - 1) { sel++; Paint(); } return;
            case Key.Enter: case Key.Space: Choose(); return;
            case Key.X: MusicPlayer.TogglePause(); playing = !playing; if (MusicPlayer.Active) SetState(playing ? RpState.Playing : RpState.Paused); return;
            case Key.PageUp: MusicPlayer.Prev(); return;
            case Key.PageDown: MusicPlayer.Next(); return;
            case Key.S: MusicPlayer.Stop(); playing = false; SetState(RpState.Stopped); nowTitle.Text = "Nothing playing"; nowSub.Text = "Pick a song and press A"; return;
            case Key.Y: OpenSearch(); return;
        }
    }

    void SetState(RpState s)
    {
        rp.State = s;
        statusIcon.Text = s == RpState.Playing ? "\u25B6" : s == RpState.Paused ? "\u275A\u275A" : "\u25A0";
        statusText.Text = s == RpState.Playing ? "Playing" : s == RpState.Paused ? "Paused" : s == RpState.Stopped ? "Stopped" : "Ready";
    }

    void OpenSearch()
    {
        if (!YtDlp.Available) { note.Text = "The YouTube part is not installed in this build."; return; }
        mode = 1; modeText.Text = "‹  " + Modes[1] + "  ›"; search.Box.Text = ""; search.Show();
        hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Cancel"));
    }
}
