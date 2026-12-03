using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// The full notification page (opened from the blue bell): newest first, new ones glow blue, Y clears all, B backs out.
public class NoticesView : Grid, IKeyHandler, ITopAware
{
    readonly Action back;
    readonly ScrollViewer scroll;
    readonly StackPanel list = new() { Spacing = 12 };
    readonly int fresh;

    public NoticesView(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        fresh = Notices.Unread;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new StackPanel { Margin = new Thickness(64, 26, 64, 70), Spacing = 8 };
        page.Children.Add(GameRowStyle.Header(s.ShellMode, null));
        var title = Ui.Text("Notifications", 34, true); title.Margin = new Thickness(0, 22, 0, 0);
        page.Children.Add(title);
        page.Children.Add(Ui.Text("Newest first. New ones glow blue.", 17, false, "#B9CDEA"));
        scroll = new ScrollViewer { Content = list, MaxHeight = 470, Margin = new Thickness(0, 10, 0, 0) };
        SizeChanged += (_, e) => scroll.MaxHeight = Math.Max(300, e.NewSize.Height - 250);
        page.Children.Add(scroll);
        Children.Add(page);
        Fill();
        Notices.MarkRead();
        hints.Set(("▲▼", "↑↓", "Scroll"), ("Y", "Y", "Clear all"), ("B", "Esc", "Back"));
    }

    void Fill()
    {
        list.Children.Clear();
        if (Notices.All.Count == 0) { list.Children.Add(Ui.Text("No notifications.", 20, false, "#B9CDEA")); return; }
        int i = 0;
        foreach (var n in Notices.All)
        {
            bool isNew = i++ < fresh;
            var sp = new StackPanel { Spacing = 4 };
            sp.Children.Add(Ui.Text((isNew ? "\u25CF  " : "") + n.Title + "   " + n.When.ToString("h:mm tt"), 21, true, isNew ? "#FFFFFF" : "#E6FFFFFF"));
            var b = Ui.Text(n.Body, 17, false, "#B9CDEA"); b.TextWrapping = TextWrapping.Wrap; sp.Children.Add(b);
            list.Children.Add(new Border
            {
                Padding = new Thickness(22, 16), CornerRadius = new CornerRadius(16), MaxWidth = 960, HorizontalAlignment = HorizontalAlignment.Left,
                Background = Ui.B("#CC0C1C3A"), BorderThickness = new Thickness(2), BorderBrush = Ui.B(isNew ? "#69B8FF" : "#1F3A6E"),
                BoxShadow = isNew ? BoxShadows.Parse("0 0 18 0 #552A7BE8") : default, Child = sp
            });
        }
    }

    public bool AtTop => scroll.Offset.Y <= 1;

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) back();
        else if (key == Key.Y) { Notices.All.Clear(); Notices.Unread = 0; Notices.Raise(); Fill(); }
        else if (key == Key.Down) scroll.Offset = new Vector(0, scroll.Offset.Y + 100);
        else if (key == Key.Up) scroll.Offset = new Vector(0, Math.Max(0, scroll.Offset.Y - 100));
    }
}
