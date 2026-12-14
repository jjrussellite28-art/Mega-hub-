using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Poster layout: a big cover, the title with Play, and the games next to it.
public sealed class PosterLook : LookBase
{
    public Action<Game>? OpenGame;
    public Action? OpenHome;
    public Action<bool>? Hints;

    static int lastFilter;
    static string? lastKey;

    string[] filters = Array.Empty<string>();
    int filter;
    Game[] view = Array.Empty<Game>();
    int zone = 1;      // 0 = top menu, 1 = Play / Details
    int nav = 1;       // 0 Home, 1 Library, 2 Favorites, 3 Apps, 4 Settings
    int btn;           // 0 Play, 1 Details, 2 Favorite star

    readonly Border bgArt = new() { Opacity = 0.34, IsHitTestVisible = false, Effect = new BlurEffect { Radius = 40 } };
    readonly List<Border> navItems = new();
    readonly Border[] buttons = new Border[3];
    readonly Grid body = new() { Margin = new Thickness(56, 8, 56, 80) };
    readonly SearchPanel search = new();
    TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");

    static readonly (string name, string glyph)[] Nav = { ("Home", ""), ("Library", ""), ("Favorites", ""), ("Tabs", "\uE8FD"), ("Apps", "\uE71D"), ("Settings", "") };

    public PosterLook(AppSettings s) : base(s)
    {
        Background = Ui.B("#07111E");
        filters = PlusParts.FilterNames();
        filter = Math.Clamp(lastFilter, 0, filters.Length - 1);
        Children.Add(GameRowStyle.Atmosphere(null));
        Children.Add(bgArt);
        Children.Add(GameRowStyle.Scrims(false));

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        Children.Add(page);

        // ---- top bar
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(40, 20, 40, 0) };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        brand.Children.Add(GameRowStyle.Mark());
        var bt = Ui.Text("MEGA HUB PLUS", 15, true, "#D5E6FB"); bt.LetterSpacing = 3;
        brand.Children.Add(bt);
        top.Children.Add(brand);
        var menu = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(36, 0, 0, 0) };
        for (int i = 0; i < Nav.Length; i++)
        {
            int idx = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(PlusParts.Glyph(Nav[i].glyph, 19)); row.Children.Add(Ui.Text(Nav[i].name, 18, true));
            var item = new Border { Padding = new Thickness(18, 9), CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            item.PointerPressed += (_, e) => { zone = 0; nav = idx; NavAction(idx); e.Handled = true; };
            navItems.Add(item); menu.Children.Add(item);
        }
        Grid.SetColumn(menu, 1); top.Children.Add(menu);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 22, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(PlusParts.PadStatus(this));
        var clock = Ui.Clock(); clock.FontSize = 22; right.Children.Add(clock);
        Grid.SetColumn(right, 2); top.Children.Add(right);
        page.Children.Add(top);

        Grid.SetRow(body, 1); page.Children.Add(body);

        search.HorizontalAlignment = HorizontalAlignment.Center; search.VerticalAlignment = VerticalAlignment.Center;
        search.Changed = () => { Sel = 0; Rebuild(); };
        search.Closed = () => Hints?.Invoke(false);
        Children.Add(search);
        Rebuild();
    }

    Game? Cur => view.Length > 0 ? view[Sel] : null;

    void Rebuild()
    {
        filters = PlusParts.FilterNames();
        if (filter >= filters.Length) filter = 0;
        lastFilter = filter;
        view = PlusParts.Filter(S, filters[filter], search.Box.Text?.Trim() ?? "");
        if (lastKey != null && Sel == 0 && string.IsNullOrWhiteSpace(search.Box.Text))
        {
            int at = Array.FindIndex(view, g => GameRowStyle.Key(g) == lastKey);
            if (at >= 0) Sel = at;
        }
        Sel = Math.Clamp(Sel, 0, Math.Max(view.Length - 1, 0));
        BuildBody();
    }

    void BuildBody()
    {
        body.Children.Clear(); body.ColumnDefinitions.Clear();
        notice = Ui.Text("", 16, false, "#FFD0A0");
        var g = Cur;
        if (g == null)
        {
            bgArt.Background = null;
            body.Children.Add(Ui.Text(filters[filter] == "All games" && string.IsNullOrWhiteSpace(search.Box.Text) ? "No games found yet. Add folders in Settings › Games." : "No games here.", 24, false, "#CCFFFFFF"));
            PaintSel();
            return;
        }
        bgArt.Background = GameLibrary.ArtBrush(GameRowStyle.WallPath(g) ?? g.CoverPath);
        body.ColumnDefinitions = new ColumnDefinitions("*,1.55*,1.15*");

        // big cover with a glowing outline
        var cover = PlusParts.Art(g, g.CoverPath ?? GameRowStyle.WallPath(g), 20);
        cover.Width = 330; cover.Height = 495; cover.BorderThickness = new Thickness(0); cover.BoxShadow = BoxShadows.Parse("0 0 30 4 #6669B8FF");
        cover.BoxShadow = BoxShadows.Parse("0 0 30 4 #884DC8FF");
        var vb = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = new Border { Padding = new Thickness(14), Child = cover }, HorizontalAlignment = HorizontalAlignment.Left };
        body.Children.Add(vb);

        // title, where it is from, buttons
        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 0, 24, 0), Spacing = 18 };
        var title = Ui.Text(g.Title, 54, true); title.TextWrapping = TextWrapping.Wrap; title.LineHeight = 58;
        mid.Children.Add(title);
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        meta.Children.Add(PlusParts.Badge(g, 34)); meta.Children.Add(Ui.Text(PlusParts.SourceOf(g) + "  ·  Installed", 20, false, "#E6FFFFFF"));
        mid.Children.Add(meta);
        if (PlayData.Last(g) is { } lp)
            mid.Children.Add(Ui.Text("Last played  ·  " + PlayData.Ago(lp), 17, false, "#CCFFFFFF"));
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, Margin = new Thickness(0, 6, 0, 0) };
        buttons[0] = PlusParts.PillButton("Play", "", true, true);
        buttons[1] = PlusParts.PillButton("Game details", "", false);
        buttons[2] = new Border
        {
            Width = 56, Height = 56, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Background = Ui.B("#CC152238"), BorderBrush = Ui.B("#556B8CAF"), Cursor = new Cursor(StandardCursorType.Hand),
            Child = PlusParts.Glyph(PlusParts.IsFav(S, g) ? "" : "", 22, PlusParts.IsFav(S, g) ? "#FFD966" : "#FFFFFF"),
        };
        buttons[0].PointerPressed += (_, e) => { Play(); e.Handled = true; };
        buttons[1].PointerPressed += (_, e) => { OpenGame?.Invoke(g); e.Handled = true; };
        buttons[2].PointerPressed += (_, e) => { ToggleFavorite(); e.Handled = true; };
        foreach (var b in buttons) bar.Children.Add(b);
        mid.Children.Add(bar);
        mid.Children.Add(notice);
        Grid.SetColumn(mid, 1); body.Children.Add(mid);

        // the games next to this one
        var side = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 14 };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        head.Children.Add(new Border { Width = 4, Height = 22, Background = Ui.B("#1FB2F5"), CornerRadius = new CornerRadius(2) });
        var recentIdx = Enumerable.Range(0, view.Length).Where(i => i != Sel && PlayData.Last(view[i]) != null).OrderByDescending(i => PlayData.Last(view[i])).Take(2).ToList();
        bool recent = recentIdx.Count >= 2;
        head.Children.Add(Ui.Text(recent ? "Recently played" : "From your library", 21, true));
        side.Children.Add(head);
        var cards = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
        foreach (int i in recent ? recentIdx : Enumerable.Range(0, view.Length).Where(i => i != Sel).OrderBy(i => Math.Abs(i - Sel)).Take(2).ToList())
        {
            int idx = i; var o = view[i];
            var art = PlusParts.Art(o, o.CoverPath ?? GameRowStyle.WallPath(o), 16);
            art.Width = 180; art.Height = 300; art.BorderThickness = new Thickness(1); art.BorderBrush = Ui.B("#4469B8FF"); art.Cursor = new Cursor(StandardCursorType.Hand);
            var cap = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(14, 0, 14, 12) };
            var ct = Ui.Text(o.Title, 18, true); ct.TextWrapping = TextWrapping.Wrap; cap.Children.Add(ct);
            cap.Children.Add(Ui.Text(PlusParts.SourceOf(o) + " · Installed", 12, false, "#CCFFFFFF"));
            var shade = new Border { Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops { new GradientStop(Color.Parse("#00000000"), 0.5), new GradientStop(Color.Parse("#E6050B16"), 1) },
            }, CornerRadius = new CornerRadius(16) };
            var stack = new Grid(); stack.Children.Add(art); stack.Children.Add(shade); stack.Children.Add(cap);
            stack.PointerPressed += (_, e) => { zone = 1; Sel = idx; BuildBody(); e.Handled = true; };
            cards.Children.Add(stack);
        }
        side.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = cards, HorizontalAlignment = HorizontalAlignment.Left });
        Grid.SetColumn(side, 2); body.Children.Add(side);
        PaintSel();
    }

    void PaintSel()
    {
        int active = filters.Length > filter && filters[filter] == "Favorites" ? 2 : 1;
        for (int i = 0; i < navItems.Count; i++)
        {
            bool isActive = i == active, focus = zone == 0 && i == nav;
            navItems[i].Background = isActive ? Ui.Grad("#1D86D6", "#1561A8") : Ui.B(focus ? "#33FFFFFF" : "#00000000");
            navItems[i].BorderBrush = Ui.B(focus ? "#FFFFFF" : isActive ? "#6FD0FF" : "#00000000");
            navItems[i].BoxShadow = isActive ? BoxShadows.Parse("0 0 18 1 #664DC8FF") : default;
        }
        if (view.Length > 0 && buttons[0] != null)
        {
            PlusParts.Focus(buttons[0], zone == 1 && btn == 0, true);
            PlusParts.Focus(buttons[1], zone == 1 && btn == 1, false);
            PlusParts.Focus(buttons[2], zone == 1 && btn == 2, false);
        }
        if (Cur is { } g) lastKey = GameRowStyle.Key(g);
    }

    void Play()
    {
        if (Cur is not { } g) return;
        if (!GameLibrary.Launch(g)) notice.Text = "Could not start " + g.Title + ".";
        else PlayData.Reset();
    }

    void ToggleFavorite()
    {
        if (Cur is not { } g) return;
        var k = GameRowStyle.Key(g);
        if (!S.Favorites.Remove(k)) S.Favorites.Add(k);
        S.Save();
        lastKey = k;
        Rebuild();
    }

    void NavAction(int i)
    {
        switch (i)
        {
            case 0: OpenHome?.Invoke(); break;
            case 1: filter = 0; zone = 1; Sel = 0; Rebuild(); break;
            case 2: filter = Math.Max(0, Array.IndexOf(filters, "Favorites")); zone = 1; Sel = 0; Rebuild(); break;
            case 3: ShowTabs?.Invoke(); break;
            case 4: OpenApps?.Invoke(); break;
            case 5: OpenSettings?.Invoke(); break;
        }
    }

    void Move(int d)
    {
        if (view.Length == 0) return;
        int n = Math.Clamp(Sel + d, 0, view.Length - 1);
        if (n == Sel) return;
        Sel = n; BuildBody();
    }

    public override void OnKey(Key key)
    {
        if (search.IsOpen) { search.OnKey(key); return; }
        if (key == Key.Y) { search.Show(); Hints?.Invoke(true); return; }
        if (key == Key.T) { ShowTabs?.Invoke(); return; }
        if (key == Key.X) { filter = (filter + 1) % filters.Length; Sel = 0; Rebuild(); return; }
        if (key == Key.S || key == Key.F2) { OpenSettings?.Invoke(); return; }

        if (zone == 0)
        {
            if (key == Key.Left) nav = Math.Max(0, nav - 1);
            else if (key == Key.Right) nav = Math.Min(Nav.Length - 1, nav + 1);
            else if (key == Key.Down || key == Key.Escape) zone = 1;
            else if (key == Key.Enter || key == Key.Space) { NavAction(nav); return; }
            PaintSel();
            return;
        }
        if (key == Key.Escape) { if (filter != 0 || !string.IsNullOrEmpty(search.Box.Text)) { search.Box.Text = ""; filter = 0; Sel = 0; Rebuild(); } else OpenHome?.Invoke(); return; }
        if (view.Length == 0) { if (key == Key.Up) { zone = 0; nav = filters[filter] == "Favorites" ? 2 : 1; PaintSel(); } return; }
        if (key == Key.Left || key == Key.PageUp) Move(-1);
        else if (key == Key.Right || key == Key.PageDown) Move(1);
        else if (key == Key.Down) { btn = Math.Min(2, btn + 1); PaintSel(); }
        else if (key == Key.Up) { if (btn > 0) { btn--; PaintSel(); } else { zone = 0; nav = filters[filter] == "Favorites" ? 2 : 1; PaintSel(); } }
        else if (key == Key.Enter || key == Key.Space)
        {
            if (btn == 0) Play(); else if (btn == 1) { if (Cur is { } g) OpenGame?.Invoke(g); } else ToggleFavorite();
        }
    }

    protected override void Refresh() => Rebuild();
}
