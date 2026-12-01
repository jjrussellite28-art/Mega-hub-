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
    int sel;

    public NewsView(AppSettings s, Action back, HintBar hints)
    {
        this.s = s; this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text("News", 30, true); title.Margin = new Thickness(0, 22, 0, 8);
        Grid.SetRow(title, 1); page.Children.Add(title);
        scroll = new ScrollViewer { Content = list, MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Left, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(scroll, 2); page.Children.Add(scroll);
        Children.Add(page);
        News.Changed = () => Avalonia.Threading.Dispatcher.UIThread.Post(Build);
        _ = News.RefreshAsync(s);
        Build();
        hints.Set(("A", "Enter", "Open story"), ("B", "Esc", "Back"));
    }

    void Build()
    {
        list.Children.Clear(); rows.Clear();
        if (News.Items.Count == 0)
        {
            list.Children.Add(Ui.Text(News.Status == "" ? "Loading..." : News.Status, 18, false, "#CCFFFFFF"));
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
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (rows.Count == 0) return;
        if (key == Key.Down) sel = Math.Min(rows.Count - 1, sel + 1);
        else if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else if (key == Key.Enter || key == Key.Space) { Open(); return; }
        else return;
        Paint();
    }
}
