using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Media home: a big featured title, then Movies and TV shows rows. Real titles come from your catalogue (Cinemeta, or TMDB with your own key).
// Rows of controls: 0 header (Home, Discover, IPTV, YouTube, More, Search), 1 the featured "Open" button, 2 Movies, 3 TV shows.
public class MediaHome : Grid, IKeyHandler
{
    readonly AppSettings s;
    readonly Action back, more, youtube;
    readonly Action<Meta> openTitle;
    readonly Action<string> flow;
    readonly HintBar hints;
    readonly SearchPanel adder = new();

    readonly Image backdrop = new() { Stretch = Stretch.UniformToFill };
    readonly TextBlock heroKind = Ui.Text("", 15, true, "#9CCBFF");
    readonly TextBlock heroTitle = Ui.Text("", 52, true);
    readonly TextBlock heroNote = Ui.Text("", 18, false, "#D2E3F5");
    readonly Border openBtn;
    readonly List<Border> navBtns = new();
    readonly List<Border>[] shelf = { new(), new() };
    readonly List<Meta>[] metas = { new(), new() };
    readonly StackPanel[] shelfRows = { new() { Orientation = Orientation.Horizontal, Spacing = 14 }, new() { Orientation = Orientation.Horizontal, Spacing = 14 } };
    readonly ScrollViewer[] scrollers = new ScrollViewer[2];
    readonly TextBlock[] shelfNote = { Ui.Text("Loading...", 16, false, "#AAFFFFFF"), Ui.Text("Loading...", 16, false, "#AAFFFFFF") };
    Meta? feature;
    int r = 2, c;
    int imgToken;

    static readonly (string name, string glyph)[] Nav = { ("Search", "\uE721"), ("Home", "\uE80F"), ("Discover", "\uE8F1"), ("Live TV", "\uE7F4"), ("YouTube", "\uE714"), ("Web links", "\uE71B"), ("Private browser", "\uE72E"), ("Official apps", "\uE8A7"), ("Add-ons", "\uE712"), ("Settings", "\uE713") };
    int rail = 1;

    public MediaHome(AppSettings s, Action back, Action<Meta> openTitle, Action<string> flow, Action more, Action youtube, HintBar hints)
    {
        this.s = s; this.back = back; this.openTitle = openTitle; this.flow = flow; this.more = more; this.youtube = youtube; this.hints = hints;
        Background = Ui.B("#07111E");
        Children.Add(backdrop);
        Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#F207111E"), 0), new GradientStop(Color.Parse("#B007111E"), 0.45), new GradientStop(Color.Parse("#2207111E"), 1) } } });
        Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#00000000"), 0.45), new GradientStop(Color.Parse("#F007111E"), 1) } } });

        var page = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("*") };

        // side tab rail (like Debrify): logo on top, the sections down the side, clock at the bottom
        var railBox = new Border { Width = 230, Background = Ui.B("#E60A1626"), BorderBrush = Ui.B("#22FFFFFF"), BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(14, 24, 14, 24) };
        var railCol = new DockPanel { LastChildFill = false };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(6, 0, 0, 26), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        brand.Children.Add(GameRowStyle.Mark()); brand.Children.Add(Ui.Text("Mega Hub +", 20, true));
        brand.PointerPressed += (_, e) => { back(); e.Handled = true; };
        DockPanel.SetDock(brand, Dock.Top); railCol.Children.Add(brand);
        var nav = new StackPanel { Spacing = 6 };
        DockPanel.SetDock(nav, Dock.Top);
        for (int i = 0; i < Nav.Length; i++)
        {
            int idx = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
            var g = PlusParts.Glyph(Nav[i].glyph, 18); g.Width = 24; g.TextAlignment = TextAlignment.Center;
            row.Children.Add(g);
            row.Children.Add(Ui.Text(Nav[i].name, 17, true));
            var b = new Border { Padding = new Thickness(14, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerPressed += (_, e) => { r = 0; c = idx; rail = idx; Paint(); Activate(); e.Handled = true; };
            navBtns.Add(b); nav.Children.Add(b);
        }
        railCol.Children.Add(nav);
        var clock = Ui.Clock(); clock.FontSize = 20; clock.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(clock, Dock.Bottom); railCol.Children.Add(clock);
        railBox.Child = railCol;
        page.Children.Add(railBox);
        adder.Box.Watermark = "Search movies and shows, then choose Done";
        adder.Margin = new Thickness(0, 10, 0, 0);
        adder.Closed = () => { var q = (adder.Box.Text ?? "").Trim(); adder.Box.Text = ""; SetHints(); if (q.Length > 0) flow("search:" + q); };

        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(44, 22, 56, 36) };
        Grid.SetColumn(main, 1); page.Children.Add(main);
        main.Children.Add(adder);

        // featured title, left
        var hero = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 700, Margin = new Thickness(0, 0, 0, 22) };
        heroTitle.TextWrapping = TextWrapping.Wrap; heroNote.TextWrapping = TextWrapping.Wrap; heroNote.MaxLines = 3; heroNote.TextTrimming = TextTrimming.CharacterEllipsis;
        heroNote.Margin = new Thickness(0, 10, 0, 0);
        openBtn = new Border { Margin = new Thickness(0, 18, 0, 0), Padding = new Thickness(28, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left, Cursor = new Cursor(StandardCursorType.Hand), Child = Ui.Text("▶  Open", 18, true) };
        openBtn.PointerPressed += (_, e) => { r = 1; c = 0; Paint(); Activate(); e.Handled = true; };
        hero.Children.Add(heroKind); hero.Children.Add(heroTitle); hero.Children.Add(heroNote); hero.Children.Add(openBtn);
        Grid.SetRow(hero, 1); main.Children.Add(hero);

        // the two rows
        var shelves = new StackPanel { Spacing = 6 };
        for (int k = 0; k < 2; k++)
        {
            shelves.Children.Add(Ui.Text(k == 0 ? "Movies" : "TV shows", 18, true));
            shelfNote[k].Margin = new Thickness(0, 4, 0, 0);
            var inner = new StackPanel();
            inner.Children.Add(shelfRows[k]); inner.Children.Add(shelfNote[k]);
            scrollers[k] = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = inner, MinHeight = 160 };
            shelves.Children.Add(scrollers[k]);
        }
        Grid.SetRow(shelves, 2); main.Children.Add(shelves);
        Children.Add(page);

        SetHeroEmpty("Media", "Loading titles...");
        SetHints();
        Paint();
        _ = Load();
    }

    void SetHints() => hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back to Tabs"), ("▲▼◀▶", "↑↓←→", "Move (left = tabs)"));

    Task<List<Meta>> Fetch(string type) => s.UseTmdbCatalog && !string.IsNullOrEmpty(s.TmdbKey) ? Tmdb.Catalog(s.TmdbKey!, type, "") : StremioAddons.Catalog(type, "");

    async Task Load()
    {
        List<Meta>[] got;
        try { got = await Task.WhenAll(Fetch("movie"), Fetch("series")); } catch { got = new[] { new List<Meta>(), new List<Meta>() }; }
        Dispatcher.UIThread.Post(() =>
        {
            for (int k = 0; k < 2; k++)
            {
                metas[k] = got[k].Take(14).ToList();
                BuildShelf(k);
            }
            var first = metas[0].Concat(metas[1]).FirstOrDefault();
            if (first != null) SetFeature(first);
            else SetHeroEmpty("Media", "Could not load titles. Check your internet connection, or open Discover or More.");
            Paint();
        });
    }

    void BuildShelf(int k)
    {
        shelfRows[k].Children.Clear(); shelf[k].Clear();
        shelfNote[k].IsVisible = metas[k].Count == 0;
        if (metas[k].Count == 0) shelfNote[k].Text = "Nothing to show. Check your internet connection.";
        for (int i = 0; i < metas[k].Count; i++)
        {
            int idx = i, kk = k; var m = metas[k][i];
            var art = new Grid();
            var img = new Image { Stretch = Stretch.UniformToFill };
            var url = m.Background ?? m.Poster;
            // the centred name is only for titles that have no picture at all
            if (url == null) art.Children.Add(new TextBlock { Text = m.Name, Foreground = Brushes.White, FontSize = 15, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10), VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center });
            art.Children.Add(img);
            if (url != null) _ = PickView.LoadImage(url, img, 480);
            var shade = new Border { VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(10, 14, 10, 8), Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#00000000"), 0), new GradientStop(Color.Parse("#E0000000"), 1) } }, Child = Ui.Text(m.Name + (string.IsNullOrEmpty(m.Year) ? "" : "  ·  " + m.Year), 14, true) };
            ((TextBlock)shade.Child).TextTrimming = TextTrimming.CharacterEllipsis;
            if (url != null) art.Children.Add(shade);
            var card = new Border { Width = 260, Height = 146, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), ClipToBounds = true, Background = Ui.B("#152A43"), Child = art, Cursor = new Cursor(StandardCursorType.Hand) };
            card.PointerEntered += (_, _) => { r = 2 + kk; c = idx; Paint(); };
            card.PointerPressed += (_, e) => { r = 2 + kk; c = idx; Paint(); Activate(); e.Handled = true; };
            shelf[k].Add(card); shelfRows[k].Children.Add(card);
        }
    }

    void SetHeroEmpty(string title, string note)
    {
        feature = null; heroKind.Text = ""; heroTitle.Text = title; heroNote.Text = note; openBtn.IsVisible = false; backdrop.Source = null;
    }

    void SetFeature(Meta m)
    {
        feature = m;
        heroKind.Text = (m.Type == "series" ? "TV SHOW" : "MOVIE") + (string.IsNullOrEmpty(m.Year) ? "" : "  ·  " + m.Year);
        heroTitle.Text = m.Name; heroTitle.FontSize = m.Name.Length > 28 ? 40 : 52;
        heroNote.Text = string.IsNullOrWhiteSpace(m.Description) ? "Press Open to see sources and details." : m.Description;
        openBtn.IsVisible = true;
        int my = ++imgToken;
        var url = m.Background ?? m.Poster;
        if (url == null) { backdrop.Source = null; return; }
        var tmp = new Image();
        _ = PickView.LoadImage(url, tmp, 1280);
        tmp.PropertyChanged += (_, e) => { if (e.Property == Image.SourceProperty && my == imgToken) backdrop.Source = tmp.Source; };
    }

    void Paint()
    {
        for (int i = 0; i < navBtns.Count; i++)
        {
            bool on = r == 0 && c == i, here = r != 0 && rail == i;
            navBtns[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B(here ? "#55265888" : "#00000000");
            navBtns[i].BorderBrush = Ui.B(on ? "#79BDFF" : here ? "#5579BDFF" : "#00FFFFFF");
        }
        bool oh = r == 1;
        openBtn.Background = oh ? Ui.Grad("#FF2E7BD6", "#FF1E4E9A") : Ui.B("#CC1B3350");
        openBtn.BorderBrush = Ui.B(oh ? "#BFE0FF" : "#55A1BBDF");
        for (int k = 0; k < 2; k++)
            for (int i = 0; i < shelf[k].Count; i++)
            {
                bool on = r == 2 + k && c == i;
                shelf[k][i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
                shelf[k][i].Opacity = on ? 1 : 0.85;
                shelf[k][i].BoxShadow = on ? BoxShadows.Parse("0 0 18 2 #409AFF88") : default;
                if (on) { shelf[k][i].BringIntoView(); if (i < metas[k].Count && feature != metas[k][i]) SetFeature(metas[k][i]); }
            }
    }

    int CountIn(int row) => row == 0 ? Nav.Length : row == 1 ? (openBtn.IsVisible ? 1 : 0) : shelf[row - 2].Count;

    void Activate()
    {
        if (r == 0)
        {
            switch (Nav[c].name)
            {
                case "Search": adder.Box.Text = ""; adder.Show(); hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Cancel")); break;
                case "Home": r = 2; c = 0; Paint(); break;
                case "Discover": flow("movie"); break;
                case "Live TV": flow("iptv"); break;
                case "YouTube": youtube(); break;
                case "Web links": flow("weblinks"); break;
                case "Private browser": flow("private"); break;
                case "Official apps": flow("official"); break;
                case "Add-ons": more(); break;
                case "Settings": flow("connections"); break;
            }

        }
        else if (r == 1) { if (feature != null) openTitle(feature); }
        else if (c < metas[r - 2].Count) openTitle(metas[r - 2][c]);
    }

    public void OnKey(Key key)
    {
        if (adder.IsOpen) { adder.OnKey(key); return; }
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Enter || key == Key.Space) { Activate(); return; }
        if (r == 0)
        {
            if (key == Key.Down) c = Math.Min(Nav.Length - 1, c + 1);
            else if (key == Key.Up) c = Math.Max(0, c - 1);
            else if (key == Key.Right) { rail = c; r = openBtn.IsVisible ? 1 : (CountIn(2) > 0 ? 2 : 3); c = 0; }
            else return;
            if (r == 0) rail = c;
        }
        else if (key == Key.Left) { if (c > 0 && r >= 2) c--; else { r = 0; c = rail; } }
        else if (key == Key.Right) { if (c < CountIn(r) - 1) c++; }
        else if (key == Key.Down || key == Key.Up)
        {
            int d = key == Key.Down ? 1 : -1, n = r + d;
            while (n >= 1 && n <= 3 && CountIn(n) == 0) n += d;
            if (n < 1 || n > 3) return;
            r = n; c = Math.Clamp(r == 1 ? 0 : c, 0, Math.Max(0, CountIn(r) - 1));
        }
        else return;
        Paint();
    }
}
