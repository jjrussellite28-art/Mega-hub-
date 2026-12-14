using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Home layout "Game Row": one row of covers, the title big underneath, the picture of the game behind everything.
public class GameRowLook : LookBase, ITopAware
{
    public static int LastSel;
    public Action<Game>? OpenGame;

    TextBlock heading = null!;
    public static int SortMode;   // 0 favorites first, 1 A-Z, 2 series order, 3 favorites only
    static readonly string[] SortNames = { "Games  ·  favorites first", "Games  ·  A to Z", "Games  ·  series order", "Games  ·  favorites only" };
    static string SortName() => SortNames[SortMode % 4];
    readonly StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 22 };
    readonly ScrollViewer scroller;
    readonly TextBlock source = Ui.Text("", 15, true, "#E6F1FF");
    readonly Border badge = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 4), HorizontalAlignment = HorizontalAlignment.Left, BorderThickness = new Thickness(1), BorderBrush = Ui.B("#668BC4FF"), Background = Ui.B("#CC1B2838") };
    readonly Image storeIcon = new() { Width = 20, Height = 20, IsVisible = false };
    readonly Image logoImg = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, MaxHeight = 170, MaxWidth = 620 };
    readonly TextBlock title = Ui.Text("", 56, true);
    readonly TextBlock empty = Ui.Text("No games found yet. Add folders in Settings › Games.", 20, false, "#CCFFFFFF");
    readonly GameRowStyle.Wall[] walls = { new(), new() };
    readonly Grid atmosphereHost = new();
    readonly List<Border> cards = new();
    GameRowReveal? reveal;
    Control scrims = new Grid();
    bool focusMode;
    DateTime lastMove = DateTime.UtcNow;
    Control? libPanel;
    int front = 1;
    int request;
    double cardW = 130;

    Action? showBanner;
    public bool AtTop => true;

    // the name without LEGO, marks, and the number/subtitle: used to keep a series together
    static string Franchise(string t)
    {
        var x = new string(t.Replace("\u2122", "").Replace("\u00AE", "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == ':').ToArray()).Trim();
        if (x.Contains("arkham")) return "batman arkham";
        int cut = x.IndexOfAny(new[] { ':', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' });
        return (cut > 0 ? x.Substring(0, cut) : x).Trim();
    }

    static int Number(string t) { var m = System.Text.RegularExpressions.Regex.Match(t, @"\b(\d{1,2})\b"); return m.Success ? int.Parse(m.Value) : 0; }

    // release date from the saved Steam details, if we have them (older first)
    static DateTime Released(Game g)
    {
        try
        {
            if (g.AppId == null) return DateTime.MaxValue;
            var f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "cache", "app_" + g.AppId + ".json");
            if (!System.IO.File.Exists(f)) return DateTime.MaxValue;
            using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(f));
            var d = doc.RootElement.GetProperty(g.AppId).GetProperty("data").GetProperty("release_date").GetProperty("date").GetString();
            return DateTime.TryParse(d, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt) ? dt : DateTime.MaxValue;
        }
        catch { return DateTime.MaxValue; }
    }

    static Game[] Ordered(AppSettings s)
    {
        var all = GameLibrary.Games.AsEnumerable();
        switch (SortMode % 4)
        {
            case 1: return all.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToArray();
            case 2: return all.OrderBy(g => Franchise(g.Title)).ThenBy(g => Number(g.Title) == 0 ? 1 : 0).ThenBy(g => Number(g.Title)).ThenBy(g => Released(g)).ThenBy(g => g.Title).ToArray();
            case 3: var f = all.Where(g => IsFav(s, g)).ToArray(); return f.Length > 0 ? f : all.ToArray();
            default: return all.OrderBy(g => IsFav(s, g) ? 0 : 1).ToArray();
        }
    }

    void CycleSort()
    {
        var keep = Games.Length > 0 ? Games[Sel] : null;
        SortMode = (SortMode + 1) % 4;
        Games = Ordered(S);
        Sel = keep == null ? 0 : Math.Max(0, Array.IndexOf(Games, keep)); LastSel = Sel;
        heading.Text = SortName() + (SortMode == 3 && !GameLibrary.Games.Any(g => IsFav(S, g)) ? "  (no favorites yet, showing all)" : "");
        BuildCards();
        if (Games.Length > 0) { reveal?.Select(Games[Sel], true); PaintSelection(Games[Sel]); }
    }

    static bool IsFav(AppSettings s, Game g) => s.Favorites.Contains(GameRowStyle.Key(g));

    public GameRowLook(AppSettings s) : base(s)
    {
        Games = Ordered(s);
        Sel = Math.Clamp(LastSel, 0, Math.Max(Games.Length - 1, 0));
        Background = Ui.B("#07111E");

        Children.Add(atmosphereHost);
        Children.Add(walls[0]); Children.Add(walls[1]);
        scrims = GameRowStyle.Scrims(false);
        scrims.Transitions = new Avalonia.Animation.Transitions { new Avalonia.Animation.DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(600) } };
        Children.Add(scrims);

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };

        // header: brand, mode, clock, settings
        var clock = Ui.Clock(); clock.FontSize = 20;
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18 };
        right.Children.Add(clock);
        var gear = new Border
        {
            Width = 42, Height = 42, CornerRadius = new CornerRadius(21), Background = Ui.B("#E8101C30"), BorderBrush = Ui.B("#558BC4FF"), BorderThickness = new Thickness(1),
            Child = new TextBlock { Text = "", FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White },
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        gear.PointerPressed += (_, e) => { OpenSettings?.Invoke(); e.Handled = true; };
        var headerItems = new List<(Border, Action)>();
        foreach (var (glyph, uri, wifi) in new[] { ("\uE701", "ms-settings:network-wifi", true), ("\uE702", "ms-settings:bluetooth", false) })
        {
            bool online = !wifi || System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
            var ic = new Border
            {
                Width = 42, Height = 42, CornerRadius = new CornerRadius(21), Background = Ui.B("#E8101C30"), BorderBrush = Ui.B("#558BC4FF"), BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.B(online ? "#FFFFFF" : "#66FFFFFF") },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            var u = uri;
            bool isWifi = wifi;
            Action openIt = () => { if (isWifi && GameRowStyle.OpenWifi != null) { GameRowStyle.OpenWifi(); return; } try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true }); } catch { } };
            ic.PointerPressed += (_, e) => { openIt(); e.Handled = true; };
            headerItems.Add((ic, openIt));
            right.Children.Add(ic);
        }
        var appsBtn = GameRowStyle.Pill("Apps");
        appsBtn.Cursor = new Cursor(StandardCursorType.Hand);
        appsBtn.PointerPressed += (_, e) => { OpenApps?.Invoke(); e.Handled = true; };
        var tabsBtn = GameRowStyle.Pill("Tabs  \u25BE  (LB)");
        tabsBtn.Cursor = new Cursor(StandardCursorType.Hand);
        tabsBtn.PointerPressed += (_, e) => { ShowTabs?.Invoke(); e.Handled = true; };
        var power = GameRowStyle.PowerButton();
        right.Children.Add(power);
        right.Children.Add(gear);
        var header = GameRowStyle.Header(s.ShellMode, right, null, false);
        foreach (var (hb, ha) in headerItems) GameRowStyle.AddHeaderItem(hb, ha);
        GameRowStyle.AddHeaderItem(power, () => GameRowStyle.OpenPower?.Invoke());
        GameRowStyle.AddHeaderItem(gear, () => OpenSettings?.Invoke());
        page.Children.Add(header);
        // the blue banner stays hidden (full screen look) until LB is pressed; it hides again after 10 seconds
        DateTime shownUntil = DateTime.MinValue;
        header.Transitions = new Avalonia.Animation.Transitions { new Avalonia.Animation.DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(220) } };   // fades in and out instead of jumping
        void Banner(bool on) { header.Opacity = on ? 1 : 0; header.IsHitTestVisible = on; }
        Banner(S.BannerAlways);
        showBanner = () => { shownUntil = DateTime.UtcNow.AddSeconds(10); Banner(true); };
        GameRowStyle.ShowHeaderNow = showBanner;
        var bt = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        bt.Tick += (_, _) =>
        {
            if (S.BannerAlways) { Banner(true); return; }
            if (header.Opacity > 0 && DateTime.UtcNow > shownUntil) { GameRowStyle.LeaveHeader(); Banner(false); }
        };
        // after about three seconds on one game the other covers fade back and only the picture and this game's cover stay (PS5 style)
        bt.Tick += (_, _) => { if (!focusMode && Games.Length > 0 && !GameRowStyle.HeaderActive && (DateTime.UtcNow - lastMove).TotalSeconds >= 3) SetFocus(true); };
        AttachedToVisualTree += (_, _) => { lastMove = DateTime.UtcNow; bt.Start(); };
        DetachedFromVisualTree += (_, _) => bt.Stop();
        Point lastPt = default;
        PointerMoved += (_, e) =>
        {
            var pt = e.GetPosition(this);
            if (Math.Abs(pt.X - lastPt.X) + Math.Abs(pt.Y - lastPt.Y) < 40) return;   // tiny mouse jitter must not bring the covers back
            lastPt = pt;
            if (focusMode) SetFocus(false); lastMove = DateTime.UtcNow; if (pt.Y < 90) showBanner?.Invoke();
        };   // the mouse at the top edge shows it too

        // the row of covers
        var lib = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
        heading = Ui.Text(SortName(), 16, true);
        heading.Margin = new Thickness(0, 0, 0, 10); heading.IsVisible = false;   // no "Games · favorites first" line
        lib.Children.Add(heading);
        scroller = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = row };
        lib.Children.Add(scroller);
        Grid.SetRow(lib, 1);
        libPanel = lib;
        lib.Transitions = new Avalonia.Animation.Transitions { new Avalonia.Animation.DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(600) } };
        page.Children.Add(lib);

        // title block, bottom left
        var summary = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        source.Margin = new Thickness(0, 0, 0, 8);
        title.TextWrapping = TextWrapping.Wrap; title.LineHeight = 58;
        badge.Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { storeIcon, source } }; badge.Margin = new Thickness(0, 0, 0, 10);
        RenderOptions.SetBitmapInterpolationMode(logoImg, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
        summary.Children.Add(badge); summary.Children.Add(logoImg); summary.Children.Add(title);
        empty.IsVisible = false; empty.TextWrapping = TextWrapping.Wrap;
        summary.Children.Add(empty);
        Grid.SetRow(summary, 2);
        page.Children.Add(summary);
        Children.Add(page);

        BuildCards();
        reveal = new GameRowReveal(PaintSelection, PaintBackdrop);
        AttachedToVisualTree += (_, _) =>
        {
            if (Games.Length > 0) reveal.Select(Games[Sel], true); else PaintSelection(null);
        };
        DetachedFromVisualTree += (_, _) => { reveal?.Dispose(); reveal = null; };
        // resizing or maximizing fires SizeChanged many times: repaint the heavy picture layers only once, after the window has settled
        var settle = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        settle.Tick += (_, _) => { settle.Stop(); reveal?.Repaint(); };
        SizeChanged += (_, _) => { ResizeCards(); settle.Stop(); settle.Start(); };
        DetachedFromVisualTree += (_, _) => settle.Stop();
    }

    void SetFocus(bool on)
    {
        focusMode = on;
        if (!on) lastMove = DateTime.UtcNow;
        scrims.Opacity = on ? 0.3 : 1;
        for (int i = 0; i < cards.Count; i++) cards[i].Opacity = on ? (i == Sel ? 1 : 0.0) : (i == Sel ? 1 : 0.82);
    }

    void BuildCards()
    {
        row.Children.Clear(); cards.Clear();
        for (int i = 0; i < Games.Length; i++)
        {
            int idx = i; var g = Games[i];
            var art = GameLibrary.ArtBrush(g.CoverPath, Stretch.UniformToFill);   // the poster fills its whole tile: no bars, no frame
            var inner = new Grid();
            if (art == null)
            {
                var (a, _, _) = GameRowStyle.Tone(g);
                var t = Ui.Text(g.Title, 15, true); t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(8);
                inner.Children.Add(t);
            }
            if (IsFav(S, g))
            {
                var star = Ui.Text("★", 20, true, "#FFD54A");
                star.HorizontalAlignment = HorizontalAlignment.Right; star.VerticalAlignment = VerticalAlignment.Top; star.Margin = new Thickness(0, 2, 6, 0);
                inner.Children.Add(star);
            }
            var card = new Border
            {
                Background = art ?? Ui.B("#152A43"), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(art == null ? 2 : 0),
                BorderBrush = Ui.B("#55A1BBDF"), Opacity = 0.82, ClipToBounds = true, Transitions = new Avalonia.Animation.Transitions { new Avalonia.Animation.DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(500) } }, Child = inner, Cursor = new Cursor(StandardCursorType.Hand),
            };
            if (art is ImageBrush ib) { ib.AlignmentY = AlignmentY.Center; }
            card.Background = art != null ? new SolidColorBrush(Color.Parse("#152A43")) : Ui.B("#152A43");
            if (art != null) { if (art is ImageBrush fb) fb.AlignmentY = AlignmentY.Center; inner.Background = art; }
            card.PointerEntered += (_, _) => { Sel = idx; LastSel = idx; reveal?.Select(Games[idx]); };
            card.PointerPressed += (_, e) => { Sel = idx; LastSel = idx; reveal?.Select(Games[idx], true); Open(); e.Handled = true; };
            cards.Add(card); row.Children.Add(card);
        }
        ResizeCards();
    }

    void ResizeCards()
    {
        cardW = Math.Clamp(Bounds.Width > 0 ? Bounds.Width * 0.115 : 150, 110, 230);
        for (int i = 0; i < cards.Count; i++)
        {
            // the cover shape follows Settings › Tile shape (the default Slim keeps the look you already have)
            double ratio = 1.5;
            if (S.Shape != TileShape.Slim && i < Games.Length) { var (tw, th) = Ui.Size(S.Shape, Games[i]); if (tw > 0) ratio = th / tw; }
            cards[i].Width = cardW; cards[i].Height = cardW * ratio;
        }
        row.Margin = new Thickness(26, 26, 26, 30);
    }

    // title, source and card highlights move at once
    void PaintSelection(Game? g)
    {
        if (g == null)
        {
            title.Text = ""; source.Text = ""; empty.IsVisible = true;
            return;
        }
        empty.IsVisible = false;
        title.Text = g.Title;
        Avalonia.Media.Imaging.Bitmap? lb = null;
        try { if (!string.IsNullOrEmpty(g.LogoPath)) lb = GameLibrary.LoadBitmap(g.LogoPath); } catch { }
        logoImg.Source = lb; logoImg.IsVisible = lb != null; title.IsVisible = lb == null;
        title.FontSize = Math.Clamp(Bounds.Width * 0.045, 34, 72); title.LineHeight = title.FontSize * 1.03;
        source.Text = g.AppId != null ? "STEAM" : g.Folder != null && g.Folder.Contains("Epic", StringComparison.OrdinalIgnoreCase) ? "EPIC GAMES" : g.Exe != null ? "ADDED BY YOU" : "";
        badge.IsVisible = source.Text != "";
        try
        {
            var nm = source.Text == "STEAM" ? "steam" : source.Text == "EPIC GAMES" ? "epic" : "";
            var ip = nm == "" ? null : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "store-icons", nm + ".png");
            var ib2 = ip != null && System.IO.File.Exists(ip) ? GameLibrary.LoadBitmap(ip) : null;
            storeIcon.Source = ib2; storeIcon.IsVisible = ib2 != null;
        }
        catch { storeIcon.IsVisible = false; }
        var (accent, _, _) = GameRowStyle.Tone(g);
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == Sel;
            cards[i].Opacity = on ? 1 : 0.82;
            cards[i].RenderTransform = on ? new ScaleTransform(1.1, 1.1) : null;
            cards[i].ZIndex = on ? 10 : 0;
            cards[i].BorderBrush = Ui.B(on ? accent : "#55A1BBDF");   // only tiles with no picture have a frame; a poster is picked with the glow
            cards[i].BoxShadow = on ? BoxShadows.Parse("0 0 26 5 " + accent + "CC") : default;
        }
        if (Sel < cards.Count) cards[Sel].BringIntoView();
    }

    // the picture behind everything changes after the pause: new layer fades in over the old one
    void PaintBackdrop(Game g)
    {
        int my = ++request;
        var path = GameRowStyle.WallPath(g);
        var bmp = GameLibrary.LoadBitmap(path);
        if (my != request || reveal?.Selected == null) return;
        int next = 1 - front;
        int fit = S.GameFit.TryGetValue(GameRowStyle.Key(g), out var f) ? f : 1;   // default: the picture fills the whole screen
        walls[next].Show(bmp, fit, Bounds.Height, true);
        walls[front].Opacity = 0;
        front = next;
        var (_, _, ambient) = GameRowStyle.Tone(g);
        atmosphereHost.Children.Clear();
        atmosphereHost.Children.Add(GameRowStyle.Atmosphere(ambient));
    }

    void Open()
    {
        if (Games.Length == 0) return;
        reveal?.RevealNow();
        LastSel = Sel;
        OpenGame?.Invoke(Games[Sel]);
    }

    void ToggleFavorite()
    {
        if (Games.Length == 0) return;
        var g = Games[Sel]; var k = GameRowStyle.Key(g);
        if (!S.Favorites.Remove(k)) S.Favorites.Add(k);
        S.Save();
        Games = Ordered(S);
        Sel = Math.Max(0, Array.IndexOf(Games, g)); LastSel = Sel;
        BuildCards();
        PaintSelection(Games[Sel]);
    }

    public override void OnKey(Key key)
    {
        bool wasFocus = focusMode; if (focusMode) SetFocus(false); lastMove = DateTime.UtcNow;
        if (wasFocus && key != Key.Enter && key != Key.Space && key != Key.S && key != Key.F2 && key != Key.Left && key != Key.Right) return;
        if (key == Key.S || key == Key.F2) { OpenSettings?.Invoke(); return; }
        if (key == Key.PageUp) { showBanner?.Invoke(); return; }   // LB: show the blue banner for 10 seconds
        if (key == Key.PageDown || key == Key.T) { ShowTabs?.Invoke(); return; }
        if (Games.Length == 0) return;
        if (key == Key.Right && Sel < Games.Length - 1) { Sel++; LastSel = Sel; reveal?.Select(Games[Sel]); }
        else if (key == Key.Left && Sel > 0) { Sel--; LastSel = Sel; reveal?.Select(Games[Sel]); }
        else if (key == Key.Enter || key == Key.Space) Open();
        else if (key == Key.Y || key == Key.F) ToggleFavorite();
        else if (key == Key.X || key == Key.O) CycleSort();
    }

    protected override void Refresh() { }
}
