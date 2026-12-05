using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Pick a tab (Games, Media, Store, Friends, News), laid out like the Apps screen.
public class TabsView : Grid, IKeyHandler, ITopAware
{
    const double Gap = 14;
    readonly Action back;
    readonly Action<int> pick;
    readonly List<Border> cards = new();
    int sel, shownCols = 7;
    readonly WrapPanel wrap;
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
        ("Browser", "Browse the web inside Mega Hub +. Nothing is saved: logins and history are wiped when you leave.", "\uE774"),
        ("Remote", "Play this PC on a phone or TV, or play your Xbox and PlayStation from here.", "\uE703"),
        ("Emulators", "Play older consoles: PlayStation, Nintendo, Xbox, Sega, arcade and more. You bring your own games.", "\uE7FC"),
        ("Files", "Your Downloads, Documents, pictures and drives, all with the controller. Open, find and tidy up files.", "\uE8B7"),
        ("VR", "Start SteamVR, the Meta Quest app or a wireless VR streamer from one screen.", "\uE7F8"),
        ("Achievements", "Search the achievements of any game, on Steam, Xbox and PlayStation, inside Mega Hub + (shows exophase.com).", "\uE735"),
    };

    // what is shown: Home and Apps first, then the tabs. Real is the old tab number; -1 = Home (front page), -2 = Apps.
    static readonly (string name, string glyph, int real)[] Shown =
    {
        ("Home", "\uE80F", -1),
        ("Games", Tabs[0].glyph, 0), ("Media", Tabs[1].glyph, 1), ("Store", Tabs[2].glyph, 2), ("Friends", Tabs[3].glyph, 3),
        ("News", Tabs[4].glyph, 4), ("YouTube", Tabs[5].glyph, 5), ("Music", Tabs[6].glyph, 6), ("Browser", Tabs[7].glyph, 7), ("Remote", Tabs[8].glyph, 8), ("Emulators", Tabs[9].glyph, 9), ("Files", Tabs[10].glyph, 10), ("VR", Tabs[11].glyph, 11), ("Achievements", Tabs[12].glyph, 12),
    };
    readonly Action? openApps;
    readonly Action? openHome;
    public bool AtTop => sel < Cols;

    public TabsView(AppSettings s, int current, Action back, Action<int> pick, HintBar hints, Action? openApps = null, Action? openHome = null)
    {
        this.back = back; this.pick = pick; this.openApps = openApps; this.openHome = openHome;
        sel = Math.Max(0, Array.FindIndex(Shown, x => x.real == current));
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
        for (int i = 0; i < Shown.Length; i++)
        {
            int idx = i;
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 10 };
            col.Children.Add(new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(13), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), HorizontalAlignment = HorizontalAlignment.Center, Child = PlusParts.Glyph(Shown[i].glyph, 24) });
            var nm = Ui.Text(Shown[i].name, 18, true); nm.HorizontalAlignment = HorizontalAlignment.Center; col.Children.Add(nm);
            var card = new Border { Height = 150, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(6), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
            card.PointerEntered += (_, _) => { sel = idx; Paint(); };
            cards.Add(card); wrap.Children.Add(card);
        }
        notice.Margin = new Thickness(4, 6, 0, 0);
        var below = new StackPanel(); below.Children.Add(wrap); below.Children.Add(notice);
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
        int cols = avail >= 1000 ? 5 : avail >= 640 ? 4 : 2;   // two even shelves at TV width
        double w = Math.Floor((avail - Gap * cols - 2) / cols);   // every card carries a right margin, so all of them count   // cards wrap onto a second row when there are more of them
        foreach (var c in cards) c.Width = w;
        shownCols = cols;
    }

    void Choose()
    {
        var r = Shown[sel].real;
        if (r == -1) { if (openHome != null) openHome(); else back(); }
        else if (r == -2) { if (openApps != null) openApps(); else back(); }
        else pick(r);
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

    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        int c = Cols;
        if (key == Key.Right && sel < Shown.Length - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(Shown.Length - 1, sel + c);
        else if (key == Key.Up) sel = Math.Max(0, sel - c);
        else if (key == Key.Enter || key == Key.Space) { Choose(); return; }
        else return;
        Paint();
    }
}
