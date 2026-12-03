using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// The notification list (battery, plugged in, updates...) and the bell in the banner.
public static class Notices
{
    public record Item(string Title, string Body, DateTime When);
    public static readonly List<Item> All = new();
    public static int Unread;
    public static event Action? Changed;

    public static void Add(string title, string body)
    {
        Dispatcher.UIThread.Post(() =>
        {
            All.Insert(0, new Item(title, body, DateTime.Now));
            if (All.Count > 30) All.RemoveAt(All.Count - 1);
            Unread++;
            Sfx.Ding();
            Changed?.Invoke();
        });
    }

    public static Action? OpenPage;   // set by the main window: opens the full notification page
    public static void Raise() => Changed?.Invoke();
    public static void MarkRead() { Unread = 0; Changed?.Invoke(); }

    const string Bell = "\uEA8F";   // Segoe MDL2 "Ringer"

    // bell with a count; blue when something is unread. Hover or A opens the list.
    public static Control Chip()
    {
        var icon = new TextBlock { Text = Bell, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        var count = Ui.Text("", 15, true, "#FFFFFF"); count.VerticalAlignment = VerticalAlignment.Center;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { icon, count } };
        var box = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 5), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B("#558BC4FF"), Background = Ui.B("#22FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
        var list = new StackPanel { Spacing = 8, MinWidth = 360, MaxWidth = 460 };
        var pop = new Popup { PlacementTarget = box, Placement = PlacementMode.Bottom, Child = new Border { Background = Ui.B("#F2141A24"), BorderBrush = Ui.B("#668BC4FF"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 12), Margin = new Thickness(0, 8, 0, 0), Child = list } };
        ((ISetLogicalParent)pop).SetParent(box);
        void Upd()
        {
            bool on = Unread > 0;
            count.Text = Unread.ToString();
            box.Background = on ? Ui.B("#FF1F6FE0") : Ui.B("#F2000000");   // black until something new arrives, then bright blue
            box.BoxShadow = on ? BoxShadows.Parse("0 0 16 0 #AA3D8BFF") : default;
            box.BorderBrush = Ui.B(on ? "#BFE0FF" : "#33FFFFFF");
            list.Children.Clear();
            if (All.Count == 0) list.Children.Add(Ui.Text("No notifications.", 17, false, "#B9CDEA"));
            foreach (var n in All.Take(6))
            {
                var t = new StackPanel();
                t.Children.Add(Ui.Text(n.Title + "   " + n.When.ToString("h:mm tt"), 17, true));
                var b = Ui.Text(n.Body, 15, false, "#B9CDEA"); b.TextWrapping = TextWrapping.Wrap; t.Children.Add(b);
                list.Children.Add(t);
            }
        }
        Action h = () => Dispatcher.UIThread.Post(Upd);
        box.AttachedToVisualTree += (_, _) => { Changed += h; Upd(); };
        box.DetachedFromVisualTree += (_, _) => { Changed -= h; pop.IsOpen = false; };
        void Open() { Upd(); pop.IsOpen = true; if (Unread > 0) { var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; d.Tick += (_, _) => { d.Stop(); MarkRead(); }; d.Start(); } }
        box.PointerEntered += (_, _) => Open();
        box.PointerExited += (_, _) => pop.IsOpen = false;
        GameRowStyle.AddHeaderItem(box, () => { pop.IsOpen = false; if (OpenPage != null) OpenPage(); else Open(); });
        box.PointerPressed += (_, e) => { if (OpenPage != null) { pop.IsOpen = false; OpenPage(); e.Handled = true; } };
        Upd();
        return box;
    }
}
