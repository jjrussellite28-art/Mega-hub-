using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Library layout: navigation rail on the left, your game list in the middle, the selected game on the right.
public sealed class LibraryLook : LookBase
{
    public Action<Game>? OpenGame;
    public Action? OpenHome;

    static int lastFilter;
    static string? lastKey;

    string[] filters = Array.Empty<string>();
    int filter;
    Game[] view = Array.Empty<Game>();
    int zone = 1;      // 0 = navigation rail, 1 = game list, 2 = buttons next to the picture
    int rail = 1;      // 0 Home, 1 Library, 2 Favorites, 3 Apps, 4 Settings
    int btn;           // 0 Play, 1 Favorite, 2 Details

    readonly StackPanel list = new() { Spacing = 6 };
    readonly ScrollViewer scroll;
    readonly List<Border> rows = new();
    readonly List<Border> railItems = new();
    readonly WrapPanel pills = new() { Orientation = Orientation.Horizontal };
    readonly TextBlock count = Ui.Text("", 15, false, "#B3FFFFFF");
    readonly SearchPanel search = new();
    readonly Border bgArt = new() { Opacity = 0.30, IsHitTestVisible = false, Effect = new BlurEffect { Radius = 36 } };
    readonly Grid detail = new();
    readonly Border[] buttons = new Border[3];
    TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    readonly TextBlock empty = Ui.Text("No games found yet. Add folders in Settings › Games.", 20, false, "#CCFFFFFF");

    static readonly (string name, string glyph)[] Rail = { ("Home", ""), ("Library", ""), ("Favorites", ""), ("Tabs", "\uE8FD"), ("Apps", "\uE71D"), ("Settings", "") };

    public LibraryLook(AppSettings s) : base(s)
    {
        Background = Ui.B("#07111E");
        filters = PlusParts.FilterNames();
        filter = Math.Clamp(lastFilter, 0, filters.Length - 1);

        Children.Add(GameRowStyle.Atmosphere(null));
        Children.Add(bgArt);
        Children.Add(GameRowStyle.Scrims(false));

        var page = new Grid { ColumnDefinitions = new ColumnDefinitions("236,*") };
        Children.Add(page);

        // ---- navigation rail
        var rb = new StackPanel { Margin = new Thickness(14, 24, 14, 20), Spacing = 8 };
        var brand = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 8, Margin = new Thickness(0, 0, 0, 26) };
        var mark = GameRowStyle.Mark(); mark.Width = 56; mark.Height = 56; mark.CornerRadius = new CornerRadius(14);
        brand.Children.Add(mark);
        var bt = Ui.Text("MEGA HUB PLUS", 13, true, "#D5E6FB"); bt.HorizontalAlignment = HorizontalAlignment.Center; bt.LetterSpacing = 3;
        brand.Children.Add(bt);
        rb.Children.Add(brand);
        for (int i = 0; i < Rail.Length; i++)
        {
            int idx = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            var g = PlusParts.Glyph(Rail[i].glyph, 22); g.Width = 30;
            row.Children.Add(g); row.Children.Add(Ui.Text(Rail[i].name, 19));
            var item = new Border { Padding = new Thickness(18, 13), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
            item.PointerPressed += (_, e) => { zone = 0; rail = idx; RailAction(idx); e.Handled = true; };
            railItems.Add(item); rb.Children.Add(item);
        }
        var railBox = new Border { Background = Ui.B("#99050C18"), BorderBrush = Ui.B("#4430A8E8"), BorderThickness = new Thickness(0, 0, 1, 0), Child = rb };
        page.Children.Add(railBox);

        // ---- middle and right: header, then list and detail
        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(28, 20, 28, 76) };
        Grid.SetColumn(main, 1); page.Children.Add(main);

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        top.Children.Add(Ui.Text("Library", 34, true));
        var pad = PlusParts.PadStatus(this); pad.Margin = new Thickness(0, 0, 22, 0); Grid.SetColumn(pad, 1); top.Children.Add(pad);
        var clock = Ui.Clock(); clock.FontSize = 20; Grid.SetColumn(clock, 2); top.Children.Add(clock);
        main.Children.Add(top);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("440,*"), Margin = new Thickness(0, 14, 0, 0) };
        Grid.SetRow(body, 1); main.Children.Add(body);

        var left = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*") };
        var searchBtn = new Border
        {
            Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(26), BorderThickness = new Thickness(1), BorderBrush = Ui.B("#66FFFFFF"), Background = Ui.B("#66101C30"), Cursor = new Cursor(StandardCursorType.Hand),
        };
        var sr = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
        sr.Children.Add(PlusParts.Glyph("", 20));
        var sTxt = Ui.Text("Search your library", 19, false, "#B3FFFFFF"); sr.Children.Add(sTxt);
        searchBtn.Child = sr;
        searchBtn.PointerPressed += (_, e) => { search.Show(); e.Handled = true; };
        left.Children.Add(searchBtn);
        search.Margin = new Thickness(0, 8, 0, 0);
        search.Changed = () => { Sel = 0; RebuildList(); sTxt.Text = string.IsNullOrWhiteSpace(search.Box.Text) ? "Search your library" : search.Box.Text; };
        search.Closed = () => { Hints?.Invoke(false); };
        Grid.SetRow(search, 1); left.Children.Add(search);
        pills.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(pills, 2); left.Children.Add(pills);
        var listBox = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(0, 10, 0, 0) };
        count.Margin = new Thickness(4, 0, 0, 8);
        listBox.Children.Add(count);
        scroll = new ScrollViewer { Content = list, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(scroll, 1); listBox.Children.Add(scroll);
        Grid.SetRow(listBox, 3); left.Children.Add(listBox);
        body.Children.Add(left);

        detail.Margin = new Thickness(26, 0, 0, 0);
        Grid.SetColumn(detail, 1); body.Children.Add(detail);

        empty.Margin = new Thickness(4, 20, 0, 0);
        RebuildList();
    }

    // called when the search closes, so the window can put the normal button hints back
    public Action<bool>? Hints;

    void RebuildList()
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

        pills.Children.Clear();
        for (int i = 0; i < filters.Length; i++)
        {
            int idx = i; bool on = i == filter;
            var p = new Border
            {
                Padding = new Thickness(16, 8), Margin = new Thickness(0, 0, 10, 8), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1), Cursor = new Cursor(StandardCursorType.Hand),
                Background = Ui.B(on ? "#1FB2F5" : "#00000000"), BorderBrush = Ui.B(on ? "#1FB2F5" : "#88FFFFFF"), Child = Ui.Text(filters[i], 16, on, on ? "#06121F" : "#FFFFFF"),
            };
            p.PointerPressed += (_, e) => { filter = idx; Sel = 0; RebuildList(); e.Handled = true; };
            pills.Children.Add(p);
        }
        count.Text = view.Length == 1 ? "1 game" : view.Length + " games";

        list.Children.Clear(); rows.Clear();
        if (view.Length == 0) list.Children.Add(empty);
        for (int i = 0; i < view.Length; i++)
        {
            int idx = i; var g = view[i];
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
            var t = Ui.Text(g.Title, 20, true); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = 300;
            text.Children.Add(t);
            text.Children.Add(Ui.Text(PlusParts.SourceOf(g) + "  ·  Installed", 14, false, "#B3FFFFFF"));
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            grid.Children.Add(PlusParts.Badge(g, 54));
            Grid.SetColumn(text, 1); grid.Children.Add(text);
            if (PlusParts.IsFav(S, g)) { var star = PlusParts.Glyph("", 18, "#FFD966"); Grid.SetColumn(star, 2); grid.Children.Add(star); }
            var row = new Border { Padding = new Thickness(14, 10), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = grid, Cursor = new Cursor(StandardCursorType.Hand) };
            row.PointerPressed += (_, e) => { zone = 1; Sel = idx; PaintSel(); e.Handled = true; };
            row.DoubleTapped += (_, e) => { Sel = idx; Play(); e.Handled = true; };
            rows.Add(row); list.Children.Add(row);
        }
        BuildDetail();
        PaintSel();
    }

    Game? Cur => view.Length > 0 ? view[Sel] : null;

    void BuildDetail()
    {
        detail.Children.Clear(); detail.RowDefinitions.Clear();
        notice = Ui.Text("", 16, false, "#FFD0A0");
        var g = Cur;
        if (g == null) { bgArt.Background = null; return; }
        bgArt.Background = GameLibrary.ArtBrush(GameRowStyle.WallPath(g) ?? g.CoverPath);

        detail.RowDefinitions = new RowDefinitions("*,Auto");
        var card = new Border { CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1), BorderBrush = Ui.B("#3369B8FF"), ClipToBounds = true, Background = Ui.B("#AA07111E") };
        var inner = new Grid();
        var art = PlusParts.Art(g, GameRowStyle.WallPath(g) ?? g.CoverPath, 0);
        inner.Children.Add(art);
        inner.Children.Add(new Border { Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops { new GradientStop(Color.Parse("#00071121"), 0.35), new GradientStop(Color.Parse("#F007111E"), 1) },
        } });
        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(28, 0, 28, 24), Spacing = 12 };
        var title = Ui.Text(g.Title, 38, true); title.TextWrapping = TextWrapping.Wrap;
        info.Children.Add(title);
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        meta.Children.Add(PlusParts.Badge(g, 30)); meta.Children.Add(Ui.Text(PlusParts.SourceOf(g) + "  ·  Installed", 18, false, "#E6FFFFFF"));
        info.Children.Add(meta);

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, Margin = new Thickness(0, 6, 0, 0) };
        buttons[0] = PlusParts.PillButton("Play", "", true);
        var fav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        bool isFav = PlusParts.IsFav(S, g);
        fav.Children.Add(PlusParts.Glyph(isFav ? "" : "", 20));
        fav.Children.Add(Ui.Text(isFav ? "Remove favorite" : "Add favorite", 20, true));
        buttons[1] = new Border { Padding = new Thickness(26, 13), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = fav, Background = Ui.B("#CC152238"), BorderBrush = Ui.B("#556B8CAF"), Cursor = new Cursor(StandardCursorType.Hand) };
        buttons[2] = PlusParts.PillButton("Details", "", false);
        buttons[0].PointerPressed += (_, e) => { Play(); e.Handled = true; };
        buttons[1].PointerPressed += (_, e) => { ToggleFavorite(); e.Handled = true; };
        buttons[2].PointerPressed += (_, e) => { OpenGame?.Invoke(g); e.Handled = true; };
        foreach (var b in buttons) bar.Children.Add(b);
        info.Children.Add(bar);
        if (PlayData.Last(g) is { } lp)
        {
            var lr = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            lr.Children.Add(PlusParts.Glyph("\uE787", 18, "#CCFFFFFF")); lr.Children.Add(Ui.Text("Last played  ·  " + PlayData.Ago(lp), 17, false, "#CCFFFFFF"));
            info.Children.Add(lr);
        }
        info.Children.Add(notice);
        inner.Children.Add(info);
        card.Child = inner;
        detail.Children.Add(card);
    }

    void PaintSel()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == Sel && view.Length > 0;
            rows[i].Background = Ui.B(on ? "#E01B4A6E" : "#00000000");
            rows[i].BorderBrush = Ui.B(on ? (zone == 1 ? "#5CC8FF" : "#3A5CC8FF") : "#00000000");
        }
        if (Sel < rows.Count && view.Length > 0) rows[Sel].BringIntoView();

        int active = filters[filter] == "Favorites" ? 2 : 1;
        for (int i = 0; i < railItems.Count; i++)
        {
            bool isActive = i == active, focus = zone == 0 && i == rail;
            railItems[i].Background = isActive ? Ui.Grad("#1D86D6", "#1561A8") : Ui.B(focus ? "#33FFFFFF" : "#00000000");
            railItems[i].BorderBrush = Ui.B(focus ? "#FFFFFF" : isActive ? "#6FD0FF" : "#00000000");
            railItems[i].BoxShadow = isActive ? BoxShadows.Parse("0 0 18 1 #664DC8FF") : default;
        }
        if (view.Length > 0 && buttons[0] != null)
        {
            PlusParts.Focus(buttons[0], zone == 1 || (zone == 2 && btn == 0), true);
            PlusParts.Focus(buttons[1], zone == 2 && btn == 1, false);
            PlusParts.Focus(buttons[2], zone == 2 && btn == 2, false);
        }
        if (Cur is { } g) lastKey = GameRowStyle.Key(g);
    }

    void Select(int i)
    {
        if (view.Length == 0) return;
        i = Math.Clamp(i, 0, view.Length - 1);
        if (i == Sel) return;
        Sel = i; BuildDetail(); PaintSel();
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
        RebuildList();
    }

    void RailAction(int i)
    {
        switch (i)
        {
            case 0: OpenHome?.Invoke(); break;
            case 1: filter = 0; zone = 1; Sel = 0; RebuildList(); break;
            case 2: filter = Math.Max(0, Array.IndexOf(filters, "Favorites")); zone = 1; Sel = 0; RebuildList(); break;
            case 3: ShowTabs?.Invoke(); break;
            case 4: OpenApps?.Invoke(); break;
            case 5: OpenSettings?.Invoke(); break;
        }
    }

    public override void OnKey(Key key)
    {
        if (search.IsOpen) { search.OnKey(key); return; }
        if (key == Key.Y) { search.Show(); Hints?.Invoke(true); return; }
        if (key == Key.T) { ShowTabs?.Invoke(); return; }
        if (key == Key.X) { filter = (filter + 1) % filters.Length; Sel = 0; RebuildList(); return; }
        if (key == Key.S || key == Key.F2) { OpenSettings?.Invoke(); return; }

        if (zone == 0)
        {
            if (key == Key.Up) rail = Math.Max(0, rail - 1);
            else if (key == Key.Down) rail = Math.Min(Rail.Length - 1, rail + 1);
            else if (key == Key.Right || key == Key.Escape) zone = 1;
            else if (key == Key.Enter || key == Key.Space) { RailAction(rail); return; }
            PaintSel();
            return;
        }
        if (zone == 2)
        {
            if (key == Key.Right) btn = Math.Min(2, btn + 1);
            else if (key == Key.Left) { if (btn == 0) zone = 1; else btn--; }
            else if (key == Key.Up || key == Key.Escape) zone = 1;
            else if (key == Key.Enter || key == Key.Space)
            {
                if (btn == 0) Play(); else if (btn == 1) ToggleFavorite(); else if (Cur is { } g) OpenGame?.Invoke(g);
                return;
            }
            PaintSel();
            return;
        }
        // the game list
        if (key == Key.Escape) { if (filter != 0 || !string.IsNullOrEmpty(search.Box.Text)) { search.Box.Text = ""; filter = 0; Sel = 0; RebuildList(); } else OpenHome?.Invoke(); return; }
        if (view.Length == 0) { if (key == Key.Left) { zone = 0; PaintSel(); } return; }
        if (key == Key.Down) Select(Sel + 1);
        else if (key == Key.Up) Select(Sel - 1);
        else if (key == Key.PageDown) Select(Sel + 7);
        else if (key == Key.PageUp) Select(Sel - 7);
        else if (key == Key.Left) { zone = 0; rail = filters[filter] == "Favorites" ? 2 : 1; PaintSel(); }
        else if (key == Key.Right) { zone = 2; btn = 0; PaintSel(); }
        else if (key == Key.Enter || key == Key.Space) Play();
    }

    protected override void Refresh() => RebuildList();
}
