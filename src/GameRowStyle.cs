using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Shared look of the Game Row home and its game page: navy night colours with a blue, mint or coral accent per game.
internal static class GameRowStyle
{
    public static string Key(Game g) => g.AppId ?? g.Title;
    public static string FileKey(Game g) => new string(Key(g).Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_').ToArray()).Trim();
    public static string CustomCover(Game g) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "custom", FileKey(g) + "_cover.jpg");

    public static (string accent, string light, string ambient) Tone(Game g)
    {
        int h = 0; foreach (var c in g.Title) h = (h * 31 + c) & 0x7fffffff;
        return (h % 3) switch
        {
            1 => ("#84E0C7", "#15443D", "#195E55"),
            2 => ("#FFAD9F", "#592E37", "#8C364D"),
            _ => ("#69B8FF", "#123C59", "#144C73"),
        };
    }

    // landscape picture for the background: SteamGridDB, then Steam's own hero, then IGDB; null = none
    public static string CustomWall(Game g) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "custom", FileKey(g) + ".jpg");
    public static string? WallPath(Game g) => (File.Exists(CustomWall(g)) ? CustomWall(g) : null) ?? Igdb.WidePath(g) ?? g.HeroPath ?? Sgdb.ArtPath(g) ?? Igdb.ArtPath(g) ?? WideArt.Existing(g);   // the game's own art, whole picture with black borders; screenshots only as a last resort

    static RadialGradientBrush Radial(double x, double y, double r, string color) => new()
    {
        Center = new RelativePoint(x, y, RelativeUnit.Relative),
        GradientOrigin = new RelativePoint(x, y, RelativeUnit.Relative),
        RadiusX = new RelativeScalar(r, RelativeUnit.Relative),
        RadiusY = new RelativeScalar(r, RelativeUnit.Relative),
        GradientStops = new GradientStops { new GradientStop(Color.Parse(color), 0), new GradientStop(Color.Parse("#00000000"), 1) },
    };

    // colour themes for the screens that have no game picture: base 1, 2, 3, glow 1, glow 2
    public static readonly (string name, string a, string b, string c, string g1, string g2)[] Themes =
    {
        ("Deep navy", "#0F2743", "#080D1A", "#200E19", "#532830", "#19504A"),
        ("Midnight purple", "#24124A", "#0C0818", "#2A0F2E", "#5A2470", "#243A78"),
        ("Forest", "#0F3A2A", "#07120E", "#1A2A12", "#3A5A20", "#16604A"),
        ("Sunset", "#4A1C2E", "#150A14", "#3A1A0A", "#8A3A20", "#6A2450"),
        ("Ocean", "#0A3A5A", "#06121C", "#082A3A", "#0E5A7A", "#14507A"),
        ("Graphite", "#22262E", "#0C0E12", "#1A1C22", "#34383F", "#2A3038"),
        ("Aurora", "#0E3550", "#241650", "#241650", "#669A73FF", "#5522F0CD"),
        ("Tech Blue", "#06202C", "#02070C", "#02070C", "#6619D3FF", "#557FEFFF"),
        ("Nebula", "#2A0F3D", "#07030F", "#07030F", "#66C06BFF", "#55FF7AD0"),
        ("Red Battlestation", "#2A0709", "#050202", "#050202", "#66FF2D3A", "#55FF8A5A"),
        ("One Dark", "#2C313A", "#21252B", "#21252B", "#6661AFEF", "#55E06C75"),
        ("Emerald Pulse", "#0F3A1C", "#04120A", "#04120A", "#662FE15B", "#55C8FF55"),
        ("Glacier", "#2A62B0", "#0B1C40", "#0B1C40", "#668CD0FF", "#55FFFFFF"),
        ("Midnight Wave", "#0F3470", "#050818", "#050818", "#665A9BFF", "#55A8DCFF"),
        ("Neon Dusk", "#2A1250", "#080818", "#080818", "#6600E8FF", "#55FF3DCB"),
        ("Sunset", "#8A2C44", "#34103C", "#34103C", "#66FF9140", "#55FFDA55"),
        ("Indigo Core", "#3A2C9A", "#150C3A", "#150C3A", "#66A090FF", "#55FFFFFF"),
        ("Arcade Red", "#5A0F1A", "#1A0508", "#1A0508", "#66FF4A55", "#55FFD23A"),
        ("Orange Swirl", "#5A2A0C", "#1C0F08", "#1C0F08", "#66FF8A1E", "#55FFFFFF"),
        ("Crystal Tower", "#0A1A4A", "#02040E", "#02040E", "#664D8BFF", "#559FD0FF"),
        ("Silk Ribbons", "#2A1068", "#0B0722", "#0B0722", "#668FB4FF", "#55FF9ADE"),
        ("Venom Blade", "#2B3338", "#14181A", "#14181A", "#666EDB2B", "#55E8F5DD"),
        ("Dusk Glow", "#0A3A8F", "#040B2B", "#040B2B", "#663D8BFF", "#557FE3FF"),
        ("Polar Pulse", "#1A2B55", "#0A1020", "#0A1020", "#66FFFFFF", "#556FA8FF"),
        ("Classic", "#161C27", "#0E1117", "#0E1117", "#664F9DFF", "#554F9DFF"),
        ("Mega Couch", "#0D1019", "#080A10", "#080A10", "#6600B8F0", "#55A6E9FF"),
        ("Deep Ocean", "#071C2A", "#050C16", "#050C16", "#6630C8F2", "#555CE6CC"),
        ("Plum Glass", "#241129", "#100A18", "#100A18", "#66CF9CFF", "#55F4A4C3"),
        ("Forest Night", "#10251D", "#070E0C", "#070E0C", "#665DDFAD", "#55BBE6C8"),
    };
    public static int ThemeIndex;

    // deep navy with soft coral and mint glows (or the theme you picked)
    public static Control Atmosphere(string? ambient = null)
    {
        var custom = Backdrops.Build();
        if (custom != null) return custom;
        var th = Themes[Math.Clamp(ThemeIndex, 0, Themes.Length - 1)];
        var g = new Grid { IsHitTestVisible = false };
        g.Children.Add(new Border { Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops { new GradientStop(Color.Parse(th.a), 0), new GradientStop(Color.Parse(th.b), 0.66), new GradientStop(Color.Parse(th.c), 1) },
        } });
        g.Children.Add(new Border { Background = Radial(0.96, 0.18, 0.46, th.g1) });
        g.Children.Add(new Border { Background = Radial(0.62, 0.61, 0.57, ambient ?? th.g2) });
        return g;
    }

    static LinearGradientBrush Lin(double x1, double y1, double x2, double y2, params (string c, double o)[] stops)
    {
        var b = new LinearGradientBrush { StartPoint = new RelativePoint(x1, y1, RelativeUnit.Relative), EndPoint = new RelativePoint(x2, y2, RelativeUnit.Relative), GradientStops = new GradientStops() };
        foreach (var (c, o) in stops) b.GradientStops.Add(new GradientStop(Color.Parse(c), o));
        return b;
    }

    // darkens the left side (for the title) and the top and bottom edges
    public static Control Scrims(bool strongLeft)
    {
        var g = new Grid { IsHitTestVisible = false };
        g.Children.Add(new Border { Background = Lin(0, 0, 1, 0, ("#07111E", 0.01), (strongLeft ? "#EE07111E" : "#E807111E", strongLeft ? 0.29 : 0.19), (strongLeft ? "#6507111E" : "#3807111E", strongLeft ? 0.59 : 0.68), ("#0007111E", 1)) });
        g.Children.Add(new Border { Background = Lin(0, 1, 0, 0, ("#070E19", 0), ("#AB070E19", 0.24), ("#00070E19", 0.57), ("#C9070E19", 1)) });
        return g;
    }

    public static LinearGradientBrush FadeX() => Lin(0, 0, 1, 0, ("#00000000", 0), ("#FF000000", 0.29));
    public static LinearGradientBrush FadeY(double edge = 0.19) => Lin(0, 1, 0, 0, ("#00000000", 0), ("#FF000000", edge), ("#FF000000", 1 - edge), ("#00000000", 1));

    public static bool SoftEdges;

    // average colour of the top or bottom rows of a picture (for the borders)
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Avalonia.Media.Imaging.Bitmap, object> edgeCache = new();
    static Color Edge(Avalonia.Media.Imaging.Bitmap b, bool top)
    {
        if (edgeCache.TryGetValue(b, out var hit) && hit is (Color t0, Color b0)) return top ? t0 : b0;
        var res = (EdgeRaw(b, true), EdgeRaw(b, false));
        try { edgeCache.Add(b, res); } catch { }
        return top ? res.Item1 : res.Item2;
    }
    static Color EdgeRaw(Avalonia.Media.Imaging.Bitmap b, bool top)
    {
        var fallback = Color.Parse("#0B1830");
        try
        {
            var f = b.Format;
            if (f == null || (f.Value != Avalonia.Platform.PixelFormats.Bgra8888 && f.Value != Avalonia.Platform.PixelFormats.Rgba8888)) return fallback;
            bool bgra = f.Value == Avalonia.Platform.PixelFormats.Bgra8888;
            int w = b.PixelSize.Width, h = b.PixelSize.Height, rows = Math.Min(6, h), stride = w * 4;
            var buf = new byte[stride * rows];
            var gh = System.Runtime.InteropServices.GCHandle.Alloc(buf, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { b.CopyPixels(new Avalonia.PixelRect(0, top ? 0 : h - rows, w, rows), gh.AddrOfPinnedObject(), buf.Length, stride); }
            finally { gh.Free(); }
            long r = 0, g = 0, bl = 0; int n = 0;
            for (int i = 0; i + 3 < buf.Length; i += 32) { if (bgra) { bl += buf[i]; g += buf[i + 1]; r += buf[i + 2]; } else { r += buf[i]; g += buf[i + 1]; bl += buf[i + 2]; } n++; }
            if (n == 0) return fallback;
            return Color.FromRgb((byte)(r / n), (byte)(g / n), (byte)(bl / n));
        }
        catch { return fallback; }
    }

    // one picture layer that can show the whole picture (soft edges) or fill the screen
    public sealed class Wall : Grid
    {
        readonly Border bars = new();
        readonly Border outer = new();
        readonly Border inner = new();
        readonly Image img = new();
        readonly Image bg = new() { Stretch = Stretch.UniformToFill, Effect = new BlurEffect { Radius = 60 }, Opacity = 1 };

        public Wall(double fadeMs = 320)
        {
            IsHitTestVisible = false;
            Opacity = 0;
            Transitions = new Transitions { new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(fadeMs) } };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
            inner.Child = img;
            outer.Child = inner;
            Children.Add(bars);
            Children.Add(bg);
            Children.Add(outer);
        }

        public void Show(Avalonia.Media.Imaging.Bitmap? bmp, int fit, double areaHeight, bool visible)
        {
            img.Source = bmp;
            bg.Source = null;
            bars.Background = null;   // near the screen shape the picture fills it (a thin slice is trimmed), so no side strips show
            if (fit == 1)
            {
                Margin = new Thickness(0);
                // automatic: never cut the picture. If it is not the screen's shape, show all of it and fill the rest with a blurred copy
                bool close = false;
                try { if (bmp != null && Bounds.Width > 0 && Bounds.Height > 0) { double ia = (double)bmp.PixelSize.Width / bmp.PixelSize.Height, sa = Bounds.Width / Bounds.Height; close = ia / sa > 0.78 && ia / sa < 1.06; } } catch { }
                img.Stretch = close ? Stretch.UniformToFill : Stretch.Uniform;
                if (!close && SoftEdges) bg.Source = bmp;
                outer.HorizontalAlignment = HorizontalAlignment.Stretch;
                outer.OpacityMask = close ? null : FadeY(0.06); inner.OpacityMask = null;
                outer.OpacityMask = null; inner.OpacityMask = null;
                outer.VerticalAlignment = VerticalAlignment.Stretch; outer.MaxHeight = double.PositiveInfinity;
                if (!close && !SoftEdges && bmp != null)
                {
                    // whole picture, borders in the picture's own edge colours; the picture sits at the top so the logo and badge fit in the bottom border
                    outer.VerticalAlignment = VerticalAlignment.Top;
                    var top = Edge(bmp, true); var bot = Edge(bmp, false);
                    bars.Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(top, 0), new GradientStop(bot, 0.5), new GradientStop(bot, 1) } };
                }
            }
            else
            {
                Margin = new Thickness(0);
                outer.HorizontalAlignment = HorizontalAlignment.Right;
                img.Stretch = Stretch.Uniform;
                outer.VerticalAlignment = VerticalAlignment.Center;
                outer.MaxHeight = Math.Max(areaHeight * 0.76, 100);
                outer.Margin = new Thickness(0);
                outer.OpacityMask = FadeX(); inner.OpacityMask = FadeY(0.23);
            }
            bg.IsVisible = bg.Source != null;   // the big blur layer is only drawn when it is really used (it made maximizing the window stall)
            Opacity = visible && bmp != null ? 0.94 : 0;
        }
    }

    public static Border Pill(string text, Control? icon = null)
    {
        return new Border
        {
            Padding = new Thickness(11, 6), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1),
            BorderBrush = Ui.B("#448BC4FF"), Background = Ui.B("#CF0B182A"), Child = Ui.Text(text, 14, false, "#D5E6FB"),
        };
    }

    static Avalonia.Media.Imaging.Bitmap? logo;
    static bool logoTried;

    // The Mega Hub + icon next to the name. Falls back to the plain "M+" box if the picture is missing.
    public static Border Mark()
    {
        if (!logoTried)
        {
            logoTried = true;
            try { logo = new Avalonia.Media.Imaging.Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://MegaHubPlus/Assets/app/megahubplus.png"))); } catch { logo = null; }
        }
        if (logo != null)
            return new Border { Width = 40, Height = 40, Child = new Image { Source = logo, Stretch = Stretch.Uniform } };
        var t = Ui.Text("M+", 15, true);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), BorderBrush = Ui.B("#6EBCFF"),
            Background = Lin(0, 0, 1, 1, ("#267ED7", 0), ("#122B55", 1)), Child = t,
        };
    }

    // set once by the main window: the logo goes back to the front page, the green plus opens Tabs
    public static bool HeaderActive => headerFocus >= 0;
    public static void LeaveHeader() { if (headerFocus >= 0) { headerFocus = -1; PaintHeader(); } }   // the controller is on the banner
    public static Action? OpenWifi;
    public static Action? OpenPower;   // the Power button in the top bar
    public static Action? OpenTabs;
    public static Action? GoHome;
    public static Action? ToggleAppMode;          // pressing the mode pill: App desktop mode <-> App window mode
    public static Func<bool>? AppFull;

    static Border? logoBtn, plusBtn;
    static Action? homeAct;
    static readonly List<(Border box, Action act)> extras = new();
    static int headerFocus = -1;   // -1 = not in the header, 0 = logo, 1 = green plus, 2... = buttons on the right

    // a screen can put its own buttons (Wi-Fi, settings...) into the header's controller path
    public static void AddHeaderItem(Border box, Action act) => extras.Add((box, act));

    static List<(Border box, Action act)> HeaderItems()
    {
        var l = new List<(Border, Action)>();
        if (logoBtn != null) l.Add((logoBtn, () => (homeAct ?? OpenTabs)?.Invoke()));
        if (plusBtn != null) l.Add((plusBtn, () => OpenTabs?.Invoke()));
        l.AddRange(extras);
        return l;
    }

    static void PaintHeader()
    {
        var items = HeaderItems();
        for (int i = 0; i < items.Count; i++)
        {
            bool on = i == headerFocus; var bx = items[i].box;
            if (bx == logoBtn) { bx.BorderBrush = on ? Brushes.White : Ui.B("#55FFFFFF"); bx.Background = on ? Ui.B("#44FFFFFF") : Ui.B("#18FFFFFF"); }
            else if (bx == plusBtn) { bx.BorderBrush = on ? Brushes.White : Ui.B("#7BE08F"); bx.BoxShadow = on ? BoxShadows.Parse("0 0 22 4 #FFFFFFAA") : BoxShadows.Parse("0 0 16 1 #553DDC84"); }
            else { bx.BorderBrush = on ? Brushes.White : Ui.B("#558BC4FF"); bx.BorderThickness = new Thickness(on ? 3 : 1); bx.BoxShadow = on ? BoxShadows.Parse("0 0 18 3 #FFFFFFAA") : default; }
        }
    }

    // Controller and keyboard: Up from the top row enters the header, Left/Right move along it, A/Enter opens, Down or B leaves.
    // a screen that hides its banner registers how to show it, so the controller is never sent to a banner you cannot see
    public static Action? ShowHeaderNow;
    public static bool HeaderKey(Avalonia.Input.Key k, object? content)
    {
        // a leftover banner from a screen that is gone must never take the controller
        if (logoBtn == null || Avalonia.VisualTree.VisualExtensions.GetVisualRoot(logoBtn) == null) { headerFocus = -1; return false; }
        if (headerFocus >= 0)
        {
            ShowHeaderNow?.Invoke();   // keeps the banner up while it is being used
            var items = HeaderItems();
            if (k == Avalonia.Input.Key.Left) headerFocus = Math.Max(0, headerFocus - 1);
            else if (k == Avalonia.Input.Key.Right) headerFocus = Math.Min(items.Count - 1, headerFocus + 1);
            else if (k == Avalonia.Input.Key.Enter || k == Avalonia.Input.Key.Space) { var f = headerFocus; headerFocus = -1; PaintHeader(); if (f < items.Count) items[f].act(); return true; }
            else if (k == Avalonia.Input.Key.Down || k == Avalonia.Input.Key.Escape || k == Avalonia.Input.Key.Back) headerFocus = -1;
            else return false;
            PaintHeader();
            return true;
        }
        if (k == Avalonia.Input.Key.Up && logoBtn != null && content is ITopAware t && t.AtTop) { headerFocus = 0; ShowHeaderNow?.Invoke(); PaintHeader(); return true; }
        return false;
    }

    // The top banner: logo (Home), name, green plus (Tabs), then mode pill and whatever the screen puts on the right.
    public static Border PowerButton()
    {
        var b = new Border
        {
            Width = 42, Height = 42, CornerRadius = new CornerRadius(21), Background = Ui.B("#E8101C30"), BorderBrush = Ui.B("#558BC4FF"), BorderThickness = new Thickness(1),
            Child = new TextBlock { Text = "\uE7E8", FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White },
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        b.PointerPressed += (_, e) => { OpenPower?.Invoke(); e.Handled = true; };
        return b;
    }

    public static Control Header(bool coupled, Control? right, Action? logo = null, bool addPower = true)
    {
        headerFocus = -1; extras.Clear(); ShowHeaderNow = null;
        var bar = new Border
        {
            CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B("#668BC4FF"),
            Background = Lin(0, 0, 1, 0, ("#E6103A7A", 0), ("#E61A56B8", 0.6), ("#E6123E80", 1)),
            Padding = new Thickness(16, 8), BoxShadow = BoxShadows.Parse("0 0 24 0 #331B5FC4"),
        };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        var mark = Mark();
        var logoRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        logoRow.Children.Add(mark); logoRow.Children.Add(Ui.Text("Mega Hub", 30, true));
        logoBtn = new Border { CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), BorderBrush = Ui.B("#55FFFFFF"), Background = Ui.B("#18FFFFFF"), Padding = new Thickness(8, 3, 14, 3), Child = logoRow, Cursor = new Cursor(StandardCursorType.Hand) };
        var home = GoHome ?? logo ?? OpenTabs;   // the logo always goes Home
        homeAct = home;
        if (home != null) logoBtn.PointerPressed += (_, e) => { home(); e.Handled = true; };
        brand.Children.Add(logoBtn);
        var plus = Ui.Text("+", 30, true, "#FFFFFF"); plus.HorizontalAlignment = HorizontalAlignment.Center; plus.VerticalAlignment = VerticalAlignment.Center; plus.Margin = new Thickness(0, -4, 0, 0);
        plusBtn = new Border
        {
            Width = 44, Height = 44, CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(2), BorderBrush = Ui.B("#7BE08F"),
            Background = Lin(0, 0, 1, 1, ("#3FA84F", 0), ("#1F6B2E", 1)), Child = plus, Cursor = new Cursor(StandardCursorType.Hand),
        };
        if (OpenTabs != null) plusBtn.PointerPressed += (_, e) => { OpenTabs(); e.Handled = true; };
        brand.Children.Add(plusBtn);
        g.Children.Add(brand);
        var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Center };
        r.Children.Add(Notices.Chip());
        r.Children.Add(DevicesChip.Chip(true));
        var modePill = Pill(coupled ? "Couch Mode" : ((AppFull?.Invoke() ?? true) ? "App Desktop Mode" : "App Window Mode"));
        if (!coupled && ToggleAppMode != null)
        {
            modePill.Cursor = new Cursor(StandardCursorType.Hand);
            Action flip = () => { ToggleAppMode!(); if (modePill.Child is TextBlock tb) tb.Text = (AppFull?.Invoke() ?? true) ? "App Desktop Mode" : "App Window Mode"; };
            modePill.PointerPressed += (_, e) => { flip(); e.Handled = true; };
            AddHeaderItem(modePill, flip);   // the controller reaches it too: Up to the banner, Right to the pill, A
        }
        r.Children.Add(modePill);
        if (right != null) r.Children.Add(right);
        if (addPower) { var pw = PowerButton(); r.Children.Add(pw); AddHeaderItem(pw, () => OpenPower?.Invoke()); }   // every screen's top bar has the Power button
        Grid.SetColumn(r, 1);
        g.Children.Add(r);
        bar.Child = g;
        PaintHeader();
        return bar;
    }
}
