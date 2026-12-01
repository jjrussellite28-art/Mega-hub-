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

    static readonly (string name, string glyph)[] Nav = { ("Home", ""), ("Discover", ""), ("IPTV", ""), ("YouTube", ""), ("More", ""), ("Search", "") };

    public MediaHome(AppSettings s, Action back, Action<Meta> openTitle, Action<string> flow, Action more, Action youtube, HintBar hints)
    {
        this.s = s; this.back = back; this.openTitle = openTitle; this.flow = flow; this.more = more; this.youtube = youtube; this.hints = hints;
        Background = Ui.B("#07111E");
        Children.Add(backdrop);
        Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#F207111E"), 0), new GradientStop(Color.Parse("#B007111E"), 0.45), new GradientStop(Color.Parse("#2207111E"), 1) } } });
        Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = new GradientStops { new GradientStop(Color.Parse("#00000000"), 0.45), new GradientStop(Color.Parse("#F007111E"), 1) } } });

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 40) };

        // header: logo (opens Tabs), the five sections, search
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        brand.Children.Add(GameRowStyle.Mark()); brand.Children.Add(Ui.Text("Mega Hub +", 22, true));
        brand.PointerPressed += (_, e) => { back(); e.Handled = true; };
        top.Children.Add(brand);
        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < Nav.Length; i++)
        {
            int idx = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(PlusParts.Glyph(Nav[i].glyph, 16));
            row.Children.Add(Ui.Text(Nav[i].name, 16, true));
            var b = new Border { Padding = new Thickness(16, 9), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerPressed += (_, e) => { r = 0; c = idx; Paint(); Activate(); e.Handled = true; };
            navBtns.Add(b);
            if (i == Nav.Length - 1) continue;
            nav.Children.Add(b);
        }
        Grid.SetColumn(nav, 1); top.Children.Add(nav);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(navBtns[Nav.Length - 1]);
        var clock = Ui.Clock(); clock.FontSize = 20; right.Children.Add(clock);
        Grid.SetColumn(right, 2); top.Children.Add(right);
        var topCol = new StackPanel(); topCol.Children.Add(top);
        adder.Box.Watermark = "Search movies and shows, then choose Done";
        adder.Margin = new Thickness(0, 10, 0, 0);
        adder.Closed = () => { var q = (adder.Box.Text ?? "").Trim(); adder.Box.Text = ""; SetHints(); if (q.Length > 0) flow("search:" + q); };
        topCol.Children.Add(adder);
        page.Children.Add(topCol);

        // featured title, left
        var hero = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 700, Margin = new Thickness(0, 0, 0, 22) };
        heroTitle.TextWrapping = TextWrapping.Wrap; heroNote.TextWrapping = TextWrapping.Wrap; heroNote.MaxLines = 3; heroNote.TextTrimming = TextTrimming.CharacterEllipsis;
        heroNote.Margin = new Thickness(0, 10, 0, 0);
        openBtn = new Border { Margin = new Thickness(0, 18, 0, 0), Padding = new Thickness(28, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left, Cursor = new Cursor(StandardCursorType.Hand), Child = Ui.Text("▶  Open", 18, true) };
        openBtn.PointerPressed += (_, e) => { r = 1; c = 0; Paint(); Activate(); e.Handled = true; };
        hero.Children.Add(heroKind); hero.Children.Add(heroTitle); hero.Children.Add(heroNote); hero.Children.Add(openBtn);
        Grid.SetRow(hero, 1); page.Children.Add(hero);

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
        Grid.SetRow(shelves, 2); page.Children.Add(shelves);
        Children.Add(page);

        SetHeroEmpty("Media", "Loading titles...");
        SetHints();
        Paint();
        _ = Load();
    }

    void SetHints() => hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back to Tabs"), ("▲▼◀▶", "↑↓←→", "Move"));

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
            bool on = r == 0 && c == i;
            navBtns[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#99101C30");
            navBtns[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#44FFFFFF");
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
                case "Home": break;
                case "Discover": flow("movie"); break;
                case "IPTV": flow("iptv"); break;
                case "YouTube": youtube(); break;
                case "More": more(); break;
                case "Search": adder.Box.Text = ""; adder.Show(); hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Cancel")); break;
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
        if (key == Key.Right) { if (c < CountIn(r) - 1) c++; }
        else if (key == Key.Left) { if (c > 0) c--; }
        else if (key == Key.Down || key == Key.Up)
        {
            int d = key == Key.Down ? 1 : -1, n = r + d;
            while (n >= 0 && n <= 3 && CountIn(n) == 0) n += d;
            if (n < 0 || n > 3) return;
            r = n; c = Math.Clamp(r == 1 ? 0 : c, 0, Math.Max(0, CountIn(r) - 1));
        }
        else return;
        Paint();
    }
}
