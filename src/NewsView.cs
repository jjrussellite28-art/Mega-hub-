using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// The News tab as its own screen (for the layouts that have no tab row). A / Enter opens the story in your browser.
public class NewsView : Grid, IKeyHandler, ITopAware
{
    readonly Action back;
    readonly AppSettings s;
    readonly StackPanel list = new() { Spacing = 6 };
    readonly ScrollViewer scroll;
    readonly List<Border> rows = new();
    readonly HintBar hints;
    readonly StackPanel top = new();
    TextBox? box; OskPanel? osk;
    readonly Border changeBtn;
    int sel;

    public NewsView(AppSettings s, Action back, HintBar hints, bool startEditing = false)
    {
        this.s = s; this.back = back; this.hints = hints;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text("News", 30, true); title.Margin = new Thickness(0, 22, 0, 8);
        top.Children.Add(title);
        changeBtn = new Border { Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), Background = Ui.B("#33408CFF"), BorderBrush = Ui.B("#4C8DFF"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10), Cursor = new Cursor(StandardCursorType.Hand), Child = Ui.Text("Y   Change news source", 17, true) };
        changeBtn.PointerPressed += (_, e) => { StartEdit(); e.Handled = true; };
        top.Children.Add(changeBtn);
        page.Children.Add(top);
        top.Margin = new Thickness(0, 0, 0, 8);
        Grid.SetRow(top, 1); top.VerticalAlignment = VerticalAlignment.Bottom;
        title.Margin = new Thickness(0, 22, 0, 8);
        scroll = new ScrollViewer { Content = list, MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Left, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(scroll, 2); page.Children.Add(scroll);
        Children.Add(page);
        News.Changed = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { Build(); if (osk == null) SetHints(); });
        _ = News.RefreshAsync(s);
        Build();
        if (startEditing) StartEdit(); else SetHints();
    }

    void SetHints() => hints.Set(News.Items.Count == 0 ? new[] { ("A", "Enter", "Add news source"), ("B", "Esc", "Back") } : new[] { ("A", "Enter", "Open story"), ("Y", "Y", "Change news source"), ("B", "Esc", "Back") });

    // the only place news sources are added: type or paste an RSS link with the on-screen keyboard
    void StartEdit()
    {
        if (osk != null) return;
        box = new TextBox { Text = s.NewsFeed ?? "", Watermark = "Paste the RSS link of your news source, then press Done", FontSize = 17, MaxWidth = 700, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        changeBtn.IsVisible = false;
        osk = new OskPanel(box, () => { s.NewsFeed = box.Text?.Trim(); if (string.IsNullOrEmpty(s.NewsFeed)) s.NewsFeed = null; s.Save(); StopEdit(); _ = News.RefreshAsync(s, true); }, StopEdit);
        top.Children.Add(box); top.Children.Add(osk);
        hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Cancel"));
    }

    void StopEdit()
    {
        if (osk != null) top.Children.Remove(osk);
        if (box != null) top.Children.Remove(box);
        osk = null; box = null;
        Build(); SetHints();
    }

    void Build()
    {
        list.Children.Clear(); rows.Clear();
        changeBtn.IsVisible = !string.IsNullOrWhiteSpace(s.NewsFeed) && osk == null;
        if (News.Items.Count == 0)
        {
            var msg = Ui.Text(News.Status == "" ? "Loading..." : News.Status, 18, false, "#CCFFFFFF"); msg.TextWrapping = TextWrapping.Wrap;
            list.Children.Add(msg);
            if (string.IsNullOrWhiteSpace(s.NewsFeed))
            {
                var add = new Border { Padding = new Thickness(24, 16), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Background = Ui.B("#55408CFF"), BorderBrush = Ui.B("#4C8DFF"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0), Child = Ui.Text("Add a news source", 20, true), Cursor = new Cursor(StandardCursorType.Hand) };
                add.PointerPressed += (_, e) => { StartEdit(); e.Handled = true; };
                list.Children.Add(add);
            }
            return;
        }
        sel = Math.Clamp(sel, 0, News.Items.Count - 1);
        for (int i = 0; i < News.Items.Count; i++)
        {
            int idx = i; var it = News.Items[i];
            var col = new StackPanel();
            var tt = Ui.Text(it.Title, 18, true); tt.TextWrapping = TextWrapping.Wrap;
            col.Children.Add(tt);
            col.Children.Add(Ui.Text(it.When, 13, false, "#AAFFFFFF"));
            var b = new Border { Padding = new Thickness(20, 12), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerPressed += (_, e) => { sel = idx; Paint(); Open(); e.Handled = true; };
            rows.Add(b); list.Children.Add(b);
        }
        Paint();
    }

    void Paint()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == sel;
            rows[i].Background = Ui.B(on ? "#55408CFF" : "#33101826");
            rows[i].BorderBrush = Ui.B(on ? "#4C8DFF" : "#22FFFFFF");
        }
        if (sel < rows.Count) rows[sel].BringIntoView();
    }

    void Open()
    {
        if (sel < News.Items.Count)
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(News.Items[sel].Link) { UseShellExecute = true }); } catch { }
    }

    public bool AtTop => sel == 0;

    public void OnKey(Key key)
    {
        if (osk != null) { if (key == Key.Escape) StopEdit(); else osk.OnKey(key); return; }
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Y || (rows.Count == 0 && (key == Key.Enter || key == Key.Space))) { StartEdit(); return; }
        if (rows.Count == 0) return;
        if (key == Key.Down) sel = Math.Min(rows.Count - 1, sel + 1);
        else if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else if (key == Key.Enter || key == Key.Space) { Open(); return; }
        else return;
        Paint();
    }
}
