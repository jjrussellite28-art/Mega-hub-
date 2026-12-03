using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace MegaHubPlus;

// Media home: your streaming apps as big tiles (Debrify and Stremio first, up to six). Each one opens as its own app, full screen. Guide brings you back.
// Rows of controls: 0 the side menu, 1 the app tiles (the last one is "Add an app").
public class MediaHome : Grid, IKeyHandler
{
    readonly AppSettings s;
    readonly Action back, youtube, addApp;
    readonly Action<string> flow, launch;
    readonly HintBar hints;
    readonly List<Border> navBtns = new();
    readonly List<Border> tiles = new();
    readonly List<ShelfFound?> found = new();
    readonly List<TextBlock> status = new();
    readonly StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 22, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    int r, c, rail;

    static readonly (string name, string glyph)[] Nav = { ("Home", ""), ("Live TV", ""), ("YouTube", ""), ("Web links", ""), ("Private browser", ""), ("Official apps", ""), ("Easynews", ""), ("Settings", "") };

    public MediaHome(AppSettings s, Action back, Action<string> flow, Action youtube, HintBar hints, Action<string> launch, Action addApp)
    {
        this.s = s; this.back = back; this.flow = flow; this.youtube = youtube; this.hints = hints; this.launch = launch; this.addApp = addApp;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        AppShelf.Seed(s);

        var page = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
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
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
            var g = PlusParts.Glyph(Nav[i].glyph, 18); g.Width = 24; g.TextAlignment = TextAlignment.Center;
            line.Children.Add(g);
            line.Children.Add(Ui.Text(Nav[i].name, 17, true));
            var b = new Border { Padding = new Thickness(14, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Child = line, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerPressed += (_, e) => { r = 0; c = idx; rail = idx; Paint(); Activate(); e.Handled = true; };
            navBtns.Add(b); nav.Children.Add(b);
        }
        railCol.Children.Add(nav);
        var clock = Ui.Clock(); clock.FontSize = 20; clock.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(clock, Dock.Bottom); railCol.Children.Add(clock);
        railBox.Child = railCol;
        page.Children.Add(railBox);

        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(44, 26, 56, 40) };
        Grid.SetColumn(main, 1); page.Children.Add(main);
        var head = new StackPanel();
        head.Children.Add(Ui.Text("Your apps", 30, true));
        head.Children.Add(Ui.Text("Pick one. It opens full screen. Press Guide to come back here.", 15, false, "#AAFFFFFF"));
        main.Children.Add(head);
        var scroll = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = row };
        Grid.SetRow(scroll, 1); main.Children.Add(scroll);
        Grid.SetRow(notice, 2); notice.TextWrapping = TextWrapping.Wrap; main.Children.Add(notice);
        Children.Add(page);

        BuildTiles();
        hints.Set(("A", "Enter", "Open"), ("X", "X", "Update"), ("Y", "Y", "Remove"), ("B", "Esc", "Back to Tabs"));
        r = 1; c = 0;
        Paint();
    }

    // 1 to 2 apps: biggest. 3 to 4: medium. 5 to 6: smallest.
    (double w, double h, double icon) Size() => s.Shelf.Count <= 2 ? (340, 470, 210) : s.Shelf.Count <= 4 ? (264, 370, 150) : (205, 290, 104);

    void BuildTiles()
    {
        row.Children.Clear(); tiles.Clear(); found.Clear(); status.Clear();
        var (w, h, icon) = Size();
        for (int i = 0; i < s.Shelf.Count; i++)
        {
            int idx = i; var e = s.Shelf[i];
            var art = new Grid { Width = icon, Height = icon, HorizontalAlignment = HorizontalAlignment.Center };
            var letter = new TextBlock { Text = e.Name.Length > 0 ? e.Name.Substring(0, 1).ToUpperInvariant() : "?", FontSize = icon / 2.4, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var plate = new Border { CornerRadius = new CornerRadius(icon / 6), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), Child = letter };
            art.Children.Add(plate);
            var pic = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(icon * 0.12) };
            RenderOptions.SetBitmapInterpolationMode(pic, BitmapInterpolationMode.HighQuality);
            art.Children.Add(pic);
            var name = Ui.Text(e.Name, Math.Max(18, icon / 7), true); name.HorizontalAlignment = HorizontalAlignment.Center; name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = w - 24;
            var st = Ui.Text("Checking...", Math.Max(13, icon / 11), false, "#BBFFFFFF"); st.HorizontalAlignment = HorizontalAlignment.Center;
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 14 };
            col.Children.Add(art); col.Children.Add(name); col.Children.Add(st);
            var tile = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            tile.PointerEntered += (_, _) => { r = 1; c = idx; Paint(); };
            tile.PointerPressed += (_, ev) => { r = 1; c = idx; Paint(); Activate(); ev.Handled = true; };
            tiles.Add(tile); found.Add(null); status.Add(st); row.Children.Add(tile);
            _ = Resolve(i, pic, plate, letter);
        }
        if (s.Shelf.Count < AppShelf.Max)
        {
            var plus = new Border { Width = 150, Height = h, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand) };
            var pc = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 10 };
            pc.Children.Add(Ui.Text("+", 56, true)); pc.Children.Add(Ui.Text("Add an app", 16, true));
            foreach (var x in pc.Children.OfType<TextBlock>()) x.HorizontalAlignment = HorizontalAlignment.Center;
            plus.Child = pc;
            int pidx = tiles.Count;
            plus.PointerEntered += (_, _) => { r = 1; c = pidx; Paint(); };
            plus.PointerPressed += (_, ev) => { r = 1; c = pidx; Paint(); Activate(); ev.Handled = true; };
            tiles.Add(plus);
            row.Children.Add(plus);
        }
    }

    // is it installed? then its own icon and "Installed", otherwise "Not installed"
    async Task Resolve(int i, Image pic, Border plate, TextBlock letter)
    {
        var e = s.Shelf[i];
        var f = await Task.Run(() => AppShelf.Find(e));
        var bmp = f == null ? null : await Task.Run(() => AppShelf.Icon(f.Path));
        Dispatcher.UIThread.Post(() =>
        {
            if (i >= found.Count || i >= status.Count || s.Shelf.Count <= i || s.Shelf[i] != e) return;
            found[i] = f;
            if (bmp != null) { pic.Source = bmp; letter.IsVisible = false; plate.Background = Ui.B("#F2101B30"); plate.BorderBrush = Ui.B("#33FFFFFF"); plate.BorderThickness = new Thickness(1); }
            status[i].Text = f == null ? "Not installed" : "Installed";
            status[i].Foreground = Ui.B(f == null ? "#FFD0A0" : "#8FE3A6");
        });
    }

    void Paint()
    {
        for (int i = 0; i < navBtns.Count; i++)
        {
            bool on = r == 0 && c == i, here = r != 0 && rail == i;
            navBtns[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B(here ? "#55265888" : "#00000000");
            navBtns[i].BorderBrush = Ui.B(on ? "#79BDFF" : here ? "#5579BDFF" : "#00FFFFFF");
        }
        for (int i = 0; i < tiles.Count; i++)
        {
            bool on = r == 1 && c == i;
            tiles[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            tiles[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            tiles[i].BoxShadow = on ? BoxShadows.Parse("0 0 22 3 #409AFF88") : default;
            if (on) tiles[i].BringIntoView();
        }
    }

    async Task Install(int i, bool update)
    {
        var e = s.Shelf[i];
        notice.Text = (update ? "Checking " : "Getting ") + e.Name + "...";
        var msg = await AppShelf.InstallOrUpdate(e, found[i]);
        Dispatcher.UIThread.Post(() => notice.Text = msg);
    }

    void Activate()
    {
        notice.Text = "";
        if (r == 0)
        {
            switch (Nav[c].name)
            {
                case "Home": r = 1; c = 0; Paint(); break;
                case "Live TV": flow("iptv"); break;
                case "YouTube": youtube(); break;
                case "Web links": flow("weblinks"); break;
                case "Private browser": flow("private"); break;
                case "Official apps": flow("official"); break;
                case "Easynews": flow("easynews"); break;
                case "Settings": flow("connections"); break;
            }
            return;
        }
        if (c >= s.Shelf.Count) { addApp(); return; }
        var f = AppShelf.Find(s.Shelf[c]);   // looked up again, in case it was just installed
        found[c] = f;
        if (f == null) _ = Install(c, false);
        else launch(f.Path);
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Enter || key == Key.Space) { Activate(); return; }
        if (r == 1 && key == Key.X && c < s.Shelf.Count) { _ = Install(c, found[c] != null); return; }
        if (r == 1 && key == Key.Y && c < s.Shelf.Count)
        {
            var gone = s.Shelf[c].Name; s.Shelf.RemoveAt(c); s.Save();
            BuildTiles(); c = Math.Min(c, tiles.Count - 1); Paint();
            notice.Text = gone + " removed. Add it back with Add an app.";
            return;
        }
        if (r == 0)
        {
            if (key == Key.Down) c = Math.Min(Nav.Length - 1, c + 1);
            else if (key == Key.Up) c = Math.Max(0, c - 1);
            else if (key == Key.Right) { rail = c; r = 1; c = 0; }
            else return;
            if (r == 0) rail = c;
        }
        else if (key == Key.Left) { if (c > 0) c--; else { r = 0; c = rail; } }
        else if (key == Key.Right) { if (c < tiles.Count - 1) c++; }
        else return;
        Paint();
    }
}
