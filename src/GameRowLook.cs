using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MegaHubPlus;

// Home layout "Game Row": one row of covers, the title big underneath, the picture of the game behind everything.
public class GameRowLook : LookBase
{
    public static int LastSel;
    public Action<Game>? OpenGame;

    readonly StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 14 };
    readonly ScrollViewer scroller;
    readonly TextBlock source = Ui.Text("", 18, true, "#E5EFFB");
    readonly Image steamIcon = new() { Width = 21, Height = 21, Stretch = Stretch.Uniform, IsVisible = false };
    readonly TextBlock title = Ui.Text("", 42, true);
    readonly Image gameLogo = new()
    {
        Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
        HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 520, MaxHeight = 140,
        Margin = new Thickness(0, 0, 0, 6), IsVisible = false, IsHitTestVisible = false,
    };
    readonly TextBlock empty = Ui.Text("No games found yet. Add folders in Settings › Games.", 20, false, "#CCFFFFFF");
    readonly GameRowStyle.Wall[] walls = { new(framed: true), new(framed: true) };
    readonly Grid atmosphereHost = new();
    readonly Control cropScrims = GameRowStyle.Scrims(false, brighterHero: true);
    readonly List<(Border Card, double Ratio)> cards = new();
    GameRowReveal? reveal;
    int front = 1;
    string? backdropPath;
    Bitmap? backdrop;

    static bool IsFav(AppSettings s, Game g) => s.Favorites.Contains(GameRowStyle.Key(g));

    public GameRowLook(AppSettings s) : base(s)
    {
        Games = GameLibrary.Games.OrderBy(g => IsFav(s, g) ? 0 : 1).ToArray();
        Sel = Math.Clamp(LastSel, 0, Math.Max(Games.Length - 1, 0));
        Background = Ui.B("#07111E");

        Children.Add(atmosphereHost);
        Children.Add(walls[0]); Children.Add(walls[1]);
        cropScrims.IsVisible = false;
        Children.Add(cropScrims);

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(64, 26, 64, 70) };

        // header: brand, mode, clock, settings
        var clock = Ui.Clock(); clock.FontSize = 20;
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
        right.Children.Add(clock);
        var gear = new Border
        {
            Padding = new Thickness(9), CornerRadius = new CornerRadius(8), Background = Ui.B("#E8101C30"), BorderBrush = Ui.B("#558BC4FF"), BorderThickness = new Thickness(1),
            Child = new TextBlock { Text = "", FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, Foreground = Brushes.White },
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        gear.PointerPressed += (_, e) => { OpenSettings?.Invoke(); e.Handled = true; };
        foreach (var (glyph, uri, wifi) in new[] { ("\uE701", "ms-settings:network-wifi", true), ("\uE702", "ms-settings:bluetooth", false), ("\uE774", "ms-settings:network-vpn", false) })
        {
            bool online = !wifi || System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
            var ic = new Border
            {
                Padding = new Thickness(9), CornerRadius = new CornerRadius(8), Background = Ui.B("#E8101C30"), BorderBrush = Ui.B("#558BC4FF"), BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, Foreground = Ui.B(online ? "#FFFFFF" : "#66FFFFFF") },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            var u = uri;
            ic.PointerPressed += (_, e) => { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true }); } catch { } e.Handled = true; };
            right.Children.Add(ic);
        }
        var appsBtn = GameRowStyle.Pill("Apps  (X)");
        appsBtn.Cursor = new Cursor(StandardCursorType.Hand);
        appsBtn.PointerPressed += (_, e) => { OpenApps?.Invoke(); e.Handled = true; };
        var tabsBtn = GameRowStyle.Pill("Tabs  \u25BE  (LB)");
        tabsBtn.Cursor = new Cursor(StandardCursorType.Hand);
        tabsBtn.PointerPressed += (_, e) => { ShowTabs?.Invoke(); e.Handled = true; };
        right.Children.Add(tabsBtn);
        right.Children.Add(appsBtn);
        right.Children.Add(gear);
        var header = GameRowStyle.Header(s.ShellMode, right);
        page.Children.Add(header);

        // the row of covers
        var lib = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
        var heading = Ui.Text("Games", 16, true);
        heading.Margin = new Thickness(0, 0, 0, 10);
        lib.Children.Add(heading);
        scroller = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = row };
        lib.Children.Add(scroller);
        Grid.SetRow(lib, 1);
        page.Children.Add(lib);

        // title block, bottom left
        var summary = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        using (var stream = Avalonia.Platform.AssetLoader.Open(new Uri("avares://MegaHubPlus/Assets/app/steam-source.png")))
            steamIcon.Source = new Bitmap(stream);
        RenderOptions.SetBitmapInterpolationMode(steamIcon, BitmapInterpolationMode.HighQuality);
        var sourceRow = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 7, Margin = new Thickness(0, 0, 0, 8),
            Children = { steamIcon, source },
        };
        title.TextWrapping = TextWrapping.Wrap; title.LineHeight = 58;
        RenderOptions.SetBitmapInterpolationMode(gameLogo, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
        summary.Children.Add(sourceRow); summary.Children.Add(gameLogo); summary.Children.Add(title);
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
        SizeChanged += (_, _) => { ResizeCards(); reveal?.Repaint(); };
    }

    void BuildCards()
    {
        row.Children.Clear(); cards.Clear();
        for (int i = 0; i < Games.Length; i++)
        {
            int idx = i; var g = Games[i];
            var path = S.Shape is TileShape.Wide or TileShape.Retro
                ? g.WideCoverPath ?? g.HeroPath ?? g.CoverPath
                : g.CoverPath;
            var (width, height) = S.Shape == TileShape.Original
                ? (GameRowStyle.ArtRatio(path) ?? 0.75, 1.0)
                : Ui.Size(S.Shape, g);
            var inner = new Grid();
            var fallback = Ui.Text(g.Title, 15, true);
            fallback.TextWrapping = TextWrapping.Wrap;
            fallback.TextAlignment = TextAlignment.Center;
            fallback.VerticalAlignment = VerticalAlignment.Center;
            fallback.Margin = new Thickness(8);
            inner.Children.Add(fallback);
            var art = new Image { Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapInterpolationMode(art, BitmapInterpolationMode.HighQuality);
            inner.Children.Add(art);
            if (IsFav(S, g))
            {
                var star = Ui.Text("★", 20, true, "#FFD54A");
                star.HorizontalAlignment = HorizontalAlignment.Right; star.VerticalAlignment = VerticalAlignment.Top; star.Margin = new Thickness(0, 2, 6, 0);
                inner.Children.Add(star);
            }
            var card = new Border
            {
                Background = Ui.B("#101B2B"), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
                BorderBrush = Ui.B("#55A1BBDF"), ClipToBounds = true, Child = inner, Cursor = new Cursor(StandardCursorType.Hand),
            };
            if (path != null)
            {
                bool loaded = false;
                card.EffectiveViewportChanged += (_, e) =>
                {
                    bool visible = e.EffectiveViewport.Intersects(new Rect(card.Bounds.Size));
                    if (visible == loaded) return;
                    loaded = visible;
                    art.Source = visible ? GameRowStyle.LoadDisplayArt(path, 960) : null;
                    fallback.IsVisible = art.Source == null;
                };
                card.DetachedFromVisualTree += (_, _) => { art.Source = null; loaded = false; };
            }
            card.PointerEntered += (_, _) => { Sel = idx; LastSel = idx; reveal?.Select(Games[idx]); };
            card.PointerPressed += (_, e) => { Sel = idx; LastSel = idx; reveal?.Select(Games[idx], true); Open(); e.Handled = true; };
            cards.Add((card, width / height)); row.Children.Add(card);
        }
        ResizeCards();
    }

    void ResizeCards()
    {
        var scale = Math.Clamp(S.GameRowTileSize, 0, 2) switch { 0 => 0.8, 2 => 1.2, _ => 1.0 };
        var height = Math.Clamp((Bounds.Height > 0 ? Bounds.Height * 0.255 : 195) * scale, 82, 330);
        foreach (var (card, ratio) in cards)
        {
            card.Width = height * ratio;
            card.Height = height;
        }
        row.Margin = new Thickness(4, 8, 4, 14);
    }

    // title, source and card highlights move at once
    void PaintSelection(Game? g)
    {
        if (g == null)
        {
            title.Text = ""; source.Text = ""; steamIcon.IsVisible = false; gameLogo.Source = null; gameLogo.IsVisible = false; empty.IsVisible = true;
            return;
        }
        empty.IsVisible = false;
        title.Text = g.Title;
        gameLogo.Source = S.GameRowUseTextTitles ? null : GameRowStyle.LoadDisplayArt(g.LogoPath, 1080);
        gameLogo.IsVisible = gameLogo.Source != null;
        title.IsVisible = !gameLogo.IsVisible;
        title.FontSize = Math.Clamp(Bounds.Width * 0.036, 28, 58);
        Avalonia.Automation.AutomationProperties.SetName(gameLogo, g.Title);
        title.LineHeight = title.FontSize * 1.14;
        source.Text = g.Source ?? (g.AppId != null ? "Steam" : g.Exe != null ? "Added by you" : "");
        steamIcon.IsVisible = string.Equals(source.Text, "Steam", StringComparison.OrdinalIgnoreCase);
        var (accent, _, _) = GameRowStyle.Tone(g);
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == Sel;
            cards[i].Card.BorderBrush = Ui.B(on ? accent : "#55A1BBDF");
            cards[i].Card.BoxShadow = on ? BoxShadows.Parse("0 0 12 0 " + accent + "66") : default;
        }
        if (Sel < cards.Count) cards[Sel].Card.BringIntoView();
    }

    // the picture behind everything changes after the pause: new layer fades in over the old one
    void PaintBackdrop(Game g)
    {
        var path = GameRowStyle.WallPath(g);
        if (path != backdropPath)
        {
            backdropPath = path;
            backdrop = GameRowStyle.LoadDisplayArt(path, 3840);
        }
        int next = 1 - front;
        int fit = S.GameFit.TryGetValue(GameRowStyle.Key(g), out var f) ? f : 0;
        cropScrims.IsVisible = fit == 1;
        walls[next].Show(backdrop, fit, Bounds.Height, true, Bounds.Width);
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
        Games = GameLibrary.Games.OrderBy(x => IsFav(S, x) ? 0 : 1).ToArray();
        Sel = Math.Max(0, Array.IndexOf(Games, g)); LastSel = Sel;
        BuildCards();
        PaintSelection(Games[Sel]);
    }

    public override void OnKey(Key key)
    {
        if (key == Key.S || key == Key.F2) { OpenSettings?.Invoke(); return; }
        if (key == Key.X) { OpenApps?.Invoke(); return; }
        if (key == Key.PageUp || key == Key.PageDown || key == Key.T) { ShowTabs?.Invoke(); return; }
        if (Games.Length == 0) return;
        if (key == Key.Right && Sel < Games.Length - 1) { Sel++; LastSel = Sel; reveal?.Select(Games[Sel]); }
        else if (key == Key.Left && Sel > 0) { Sel--; LastSel = Sel; reveal?.Select(Games[Sel]); }
        else if (key == Key.Enter || key == Key.Space) Open();
        else if (key == Key.Y) ToggleFavorite();
    }

    protected override void Refresh() { }
}
