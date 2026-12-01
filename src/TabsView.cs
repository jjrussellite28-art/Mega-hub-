using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Pick a tab (Games, Media, Store, Friends, News), laid out like the Apps screen.
public class TabsView : Grid, IKeyHandler
{
    const double Gap = 14;
    readonly Action back;
    readonly Action<int> pick;
    readonly List<Border> cards = new();
    int sel, shownCols = 7;
    readonly WrapPanel wrap;
    Border summary = new();
    readonly TextBlock sumTitle = Ui.Text("", 40, true);
    readonly TextBlock sumNote = Ui.Text("", 18, false, "#BFD3E8");
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");

    static readonly (string name, string note, string glyph)[] Tabs =
    {
        ("Games", "Open your game library and pick what to play.", ""),
        ("Media", "Browse streaming sources and videos from your PC.", ""),
        ("Store", "See your game stores and the games you own.", ""),
        ("Friends", "Find Steam friends and see your playtime and achievements.", ""),
        ("News", "Read headlines from your connected news feed.", ""),
        ("YouTube", "Watch inside Mega Hub +: the official YouTube website, or Guest Browse with no account.", ""),
        ("Music", "Open the music player and browse background music.", ""),
    };

    public TabsView(AppSettings s, int current, Action back, Action<int> pick, HintBar hints)
    {
        this.back = back; this.pick = pick; sel = current;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, back));
        var title = Ui.Text("Tabs", 30, true); title.Margin = new Thickness(0, 22, 0, 4);
        var sub = Ui.Text("Pick where you want to go.", 15, false, "#AAFFFFFF");
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);

        wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 0) };
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 10 };
            col.Children.Add(new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(13), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), HorizontalAlignment = HorizontalAlignment.Center, Child = PlusParts.Glyph(Tabs[i].glyph, 24) });
            var nm = Ui.Text(Tabs[i].name, 18, true); nm.HorizontalAlignment = HorizontalAlignment.Center; col.Children.Add(nm);
            var card = new Border { Height = 150, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(6), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
            card.PointerEntered += (_, _) => { sel = idx; Paint(); };
            cards.Add(card); wrap.Children.Add(card);
        }
        // the big summary under the row: what the lit card leads to
        sumTitle.TextWrapping = TextWrapping.Wrap;
        sumNote.TextWrapping = TextWrapping.Wrap; sumNote.MaxWidth = 640;
        var sumText = new StackPanel(); sumText.Children.Add(sumTitle); sumText.Children.Add(sumNote);
        summary = new Border
        {
            Margin = new Thickness(0, 4, 0, 0), Padding = new Thickness(30, 24), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1),
            BorderBrush = Ui.B("#553D607B"), Background = Ui.Grad("#D9142842", "#D60B1828"), Child = sumText,
        };
        notice.Margin = new Thickness(4, 6, 0, 0);
        var below = new StackPanel(); below.Children.Add(wrap); below.Children.Add(summary); below.Children.Add(notice);
        Grid.SetRow(below, 2); page.Children.Add(below);
        Children.Add(page);
        SizeChanged += (_, _) => ArrangeCards();
        ArrangeCards();
        Paint();
        hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back"));
    }

    // one row of seven at TV width; on narrow windows the cards wrap
    void ArrangeCards()
    {
        double avail = Math.Max(300, Bounds.Width - 128);
        int cols = avail >= 1000 ? Tabs.Length : avail >= 640 ? 4 : 2;
        double w = Math.Floor((avail - Gap * (cols - 1)) / cols);
        foreach (var c in cards) c.Width = w;
        shownCols = cols;
    }

    void Choose()
    {
        pick(sel);
    }

    int Cols => Math.Max(1, shownCols);

    void Paint()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == sel;
            cards[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.Grad("#E61A3049", "#E6101D30");
            cards[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#6641617F");
            cards[i].BoxShadow = on ? BoxShadows.Parse("0 0 18 1 #409AFF55") : default;
        }
        sumTitle.Text = Tabs[sel].name; sumNote.Text = Tabs[sel].note;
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
