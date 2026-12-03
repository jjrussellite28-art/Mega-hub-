using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System.Net.Http;

namespace MegaHubPlus;

public record PickItem(string Name, string Note, string? Image, object? Tag);

// A screen of tiles to choose from: posters (movies/shows) or wide rows (episodes, streams, add-ons). Items can arrive later.
public class PickView : Grid, IKeyHandler, ITopAware
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    readonly Action back;
    readonly Action<PickItem> choose;
    readonly bool posters;
    readonly WrapPanel wrap = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
    readonly TextBlock title, sub, notice = Ui.Text("", 15, false, "#FFD0A0");
    readonly SearchPanel search;
    Action<string>? textDone;
    public PickItem? Current => sel >= 0 && sel < items.Count ? items[sel] : null;
    public void AskText(string watermark, Action<string>? done) { textDone = done; search.Box.Watermark = watermark; search.Box.Text = ""; search.Show(); hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Cancel")); }
    readonly HintBar hints;
    readonly Func<string, Task>? onSearch;
    readonly List<Border> cards = new();
    List<PickItem> items = new();
    int sel;
    public bool Landscape;
    public bool Big;   // service tiles: bigger squares with a round badge, like Debrify's service cards
    double W => posters ? (Landscape ? 280 : 170) : Big ? 370 : 520;
    double H => posters ? (Landscape ? 232 : 300) : Big ? 176 : 72;
    const double Gap = 14;

    public PickView(AppSettings s, string titleText, string subText, bool posters, Action back, Action<PickItem> choose, HintBar hints, Func<string, Task>? onSearch = null, string? extraHint = null)
    {
        this.back = back; this.choose = choose; this.posters = posters; this.hints = hints; this.onSearch = onSearch;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        title = Ui.Text(titleText, 28, true); title.Margin = new Thickness(0, 20, 0, 4);
        sub = Ui.Text(subText, 15, false, "#AAFFFFFF");
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub); head.Children.Add(notice);
        search = new SearchPanel { Margin = new Thickness(0, 8, 0, 0) };
        search.Box.Watermark = "Type, then choose Done";
        search.Closed = () =>
        {
            var q = search.Box.Text?.Trim() ?? ""; search.Box.Text = ""; SetHints();
            var d = textDone; textDone = null;
            if (q.Length == 0) return;
            if (d != null) d(q); else if (onSearch != null) _ = onSearch(q);
        };
        head.Children.Add(search);
        Grid.SetRow(head, 1); page.Children.Add(head);
        var sc = new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(sc, 2); page.Children.Add(sc);
        Children.Add(page);
        this.extraHint = extraHint;
        SetHints();
    }

    readonly string? extraHint;
    (string, string, string)[]? customHints;
    public void SetTitle(string head, string note) { Dispatcher.UIThread.Post(() => { title.Text = head; sub.Text = note; }); }
    public void SetCustomHints(params (string, string, string)[] h) { customHints = h; SetHints(); }
    void SetHints()
    {
        if (customHints != null) { hints.Set(customHints); return; }
        var l = new List<(string, string, string)> { ("A", "Enter", "Open"), ("B", "Esc", "Back") };
        if (onSearch != null) l.Insert(1, ("Y", "Y", "Search"));
        if (extraHint != null) l.Insert(1, ("X", "X", extraHint));
        hints.Set(l.ToArray());
    }

    public Action? OnX, OnY, OnLb, OnRb, OnStart;

    public void Say(string text) => Dispatcher.UIThread.Post(() => { notice.Text = text; });

    public void SetItems(List<PickItem> list, string? empty = null)
    {
        Dispatcher.UIThread.Post(() =>
        {
            items = list; wrap.Children.Clear(); cards.Clear(); sel = 0;
            notice.Text = list.Count == 0 ? (empty ?? "Nothing here.") : "";
            for (int i = 0; i < list.Count; i++)
            {
                int idx = i; var it = list[i];
                var name = Ui.Text(it.Name, posters ? 14 : 17, true); name.TextTrimming = TextTrimming.CharacterEllipsis;
                var note = Ui.Text(it.Note, 12, false, "#99FFFFFF"); note.TextTrimming = TextTrimming.CharacterEllipsis;
                Control inner;
                if (posters)
                {
                    var img = new Image { Height = Landscape ? 150 : 232, Stretch = Stretch.UniformToFill };
                    var box = new Border { Height = Landscape ? 150 : 232, CornerRadius = new CornerRadius(14), ClipToBounds = true, Background = Ui.B("#22FFFFFF"), Child = img, BoxShadow = BoxShadows.Parse("0 6 16 0 #88000000") };
                    var sp = new StackPanel { Spacing = 3 }; sp.Children.Add(box); sp.Children.Add(name); sp.Children.Add(note);
                    inner = sp;
                    if (it.Image != null) _ = LoadImage(it.Image, img);
                }
                else
                {
                    var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; sp.Children.Add(name); sp.Children.Add(note);
                    inner = sp;
                    if (Big)
                    {
                        string[] cols = { "#2E7BD6", "#8E5BD9", "#D9822B", "#2FA37A", "#C94F7C", "#4FA3C9" };
                        var raw = it.Name.TrimStart('✔', '○', ' ');
                        var letter = new TextBlock { Text = raw.Length > 0 ? raw.Substring(0, 1).ToUpperInvariant() : "?", Foreground = Brushes.White, FontSize = 22, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                        var badge = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Background = Ui.B(cols[Math.Abs(raw.GetHashCode()) % cols.Length]), Child = letter, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };
                        bool ok = it.Note.StartsWith("Connected") || it.Note.StartsWith("Installed");
                        var pill = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 3), Background = Ui.B(ok ? "#3329C46B" : "#33FFFFFF"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0), Child = Ui.Text(ok ? "CONNECTED" : "NOT CONNECTED", 11, true, ok ? "#6BE3A0" : "#BBFFFFFF") };
                        note.TextWrapping = TextWrapping.Wrap; note.TextTrimming = TextTrimming.None; note.MaxLines = 2;
                        var big = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                        big.Children.Add(badge); big.Children.Add(name); big.Children.Add(note); big.Children.Add(pill);
                        inner = big;
                    }
                }
                var card = new Border { Width = W, Height = H, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(posters ? 6 : 16, posters ? 6 : 0), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(3), Child = inner, Cursor = new Cursor(StandardCursorType.Hand) };
                card.PointerPressed += (_, e) => { sel = idx; Paint(); choose(items[idx]); e.Handled = true; };
                cards.Add(card); wrap.Children.Add(card);
            }
            Paint();
        });
    }

    static readonly SemaphoreSlim gate = new(6);
    internal static async Task LoadImage(string url, Image target, int width = 320)
    {
        await gate.WaitAsync();
        try
        {
            var bytes = await http.GetByteArrayAsync(url);
            using var ms = new MemoryStream(bytes);
            var bmp = Bitmap.DecodeToWidth(ms, width);
            Dispatcher.UIThread.Post(() => target.Source = bmp);
        }
        catch { }
        finally { gate.Release(); }
    }

    public bool AtTop => sel < Cols;
    int Cols => Math.Max(1, (int)((Bounds.Width - 128 + Gap) / (W + Gap)));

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
        if (search.IsOpen) { search.OnKey(key); return; }
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Y && OnY != null) { OnY(); return; }
        if (key == Key.Y && onSearch != null) { AskText("Search, then choose Done", null); return; }
        if (key == Key.X && OnX != null) { OnX(); return; }
        if (key == Key.PageUp && OnLb != null) { OnLb(); return; }
        if (key == Key.PageDown && OnRb != null) { OnRb(); return; }
        if (key == Key.S && OnStart != null) { OnStart(); return; }
        int n = items.Count; if (n == 0) return;
        int c = Cols;
        if (key == Key.Right && sel < n - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(n - 1, sel + c);
        else if (key == Key.Up) sel = Math.Max(0, sel - c);
        else if ((key == Key.Enter || key == Key.Space)) { choose(items[sel]); return; }
        else return;
        Paint();
    }
}
