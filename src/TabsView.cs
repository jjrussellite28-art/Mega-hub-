using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Pick a tab (Games, Media, Store, Friends, News), laid out like the Apps screen.
public class TabsView : Grid, IKeyHandler
{
    const double TileW = 250, TileH = 84, Gap = 14;
    readonly Action back;
    readonly Action<int> pick;
    readonly List<Border> cards = new();
    int sel;
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");

    static readonly (string name, string note, string glyph)[] Tabs =
    {
        ("Games", "Your game library", ""),
        ("Media", "Streaming and your files", ""),
        ("Store", "Coming soon", ""),
        ("Friends", "Steam friends, playtime, achievements", ""),
        ("News", "Headlines from your feed", ""),
        ("YouTube", "Videos, no account needed", ""),
        ("Music", "Spinning disc and background music", ""),
        ("Discord", "Chat and voice on the Discord website", ""),
    };

    public TabsView(AppSettings s, int current, Action back, Action<int> pick, HintBar hints)
    {
        this.back = back; this.pick = pick; sel = current;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text("Tabs", 30, true); title.Margin = new Thickness(0, 22, 0, 4);
        var sub = Ui.Text("Pick where you want to go.", 15, false, "#AAFFFFFF");
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);

        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            var badge = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), Child = PlusParts.Glyph(Tabs[i].glyph, 24) };
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            text.Children.Add(Ui.Text(Tabs[i].name, 18, true));
            text.Children.Add(Ui.Text(Tabs[i].note, 13, false, "#99FFFFFF"));
            var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(badge); row.Children.Add(text);
            var card = new Border { Width = TileW, Height = TileH, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(14, 0), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
            cards.Add(card); wrap.Children.Add(card);
        }
        notice.Margin = new Thickness(4, 6, 0, 0);
        var below = new StackPanel(); below.Children.Add(wrap); below.Children.Add(notice);
        Grid.SetRow(below, 2); page.Children.Add(below);
        Children.Add(page);
        Paint();
        hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back"));
    }

    void Choose()
    {
        if (Tabs[sel].name is "Store") { notice.Text = Tabs[sel].name + " is coming soon. Nothing is behind it yet."; return; }
        pick(sel);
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
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        int c = Cols;
        if (key == Key.Right && sel < Tabs.Length - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(Tabs.Length - 1, sel + c);
        else if (key == Key.Up) sel = Math.Max(0, sel - c);
        else if (key == Key.Enter || key == Key.Space) { Choose(); return; }
        else return;
        Paint();
    }
}
