using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MegaHubPlus;

// Shared look of the Game Row home and its game page: navy night colours with a blue, mint or coral accent per game.
internal static class GameRowStyle
{
    public static string Key(Game g) => g.AppId ?? g.Title;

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

    // Prefer a Steam hero already cached on this PC before optional providers.
    public static string? WallPath(Game g) => g.HeroPath ?? Sgdb.ArtPath(g) ?? Igdb.ArtPath(g);

    public static double? ArtRatio(string? path)
    {
        var size = ArtSize(path);
        return size is { } pixels ? (double)pixels.Width / pixels.Height : null;
    }

    static PixelSize? ArtSize(string? path)
    {
        if (path == null) return null;
        try
        {
            using var codec = SkiaSharp.SKCodec.Create(path);
            if (codec is { Info.Width: > 0, Info.Height: > 0 })
                return new PixelSize(codec.Info.Width, codec.Info.Height);
        }
        catch { }
        return null;
    }

    // Display-sized images bypass the library's shared full-resolution bitmap cache.
    public static Bitmap? LoadDisplayArt(string? path, int maxEdge)
    {
        if (path == null || ArtSize(path) is not { } size) return null;
        try
        {
            if (size.Width <= maxEdge && size.Height <= maxEdge) return new Bitmap(path);
            using var stream = File.OpenRead(path);
            return size.Width >= size.Height
                ? Bitmap.DecodeToWidth(stream, maxEdge, BitmapInterpolationMode.HighQuality)
                : Bitmap.DecodeToHeight(stream, maxEdge, BitmapInterpolationMode.HighQuality);
        }
        catch { return null; }
    }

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
    public static Control Scrims(bool strongLeft, bool brighterHero = false)
    {
        var g = new Grid { IsHitTestVisible = false };
        if (brighterHero)
        {
            g.Children.Add(new Border { Background = Lin(0, 0, 1, 0, ("#DD07111E", 0), ("#7707111E", 0.24), ("#0007111E", 0.61)) });
            g.Children.Add(new Border { Background = Lin(0, 0, 0, 1, ("#EA070E19", 0), ("#00070E19", 0.30), ("#00070E19", 0.64), ("#FA070E19", 0.94)) });
            return g;
        }
        g.Children.Add(new Border { Background = Lin(0, 0, 1, 0, ("#07111E", 0.01), (strongLeft ? "#EE07111E" : "#E807111E", strongLeft ? 0.29 : 0.19), (strongLeft ? "#6507111E" : "#3807111E", strongLeft ? 0.59 : 0.68), ("#0007111E", 1)) });
        g.Children.Add(new Border { Background = Lin(0, 1, 0, 0, ("#070E19", 0), ("#AB070E19", 0.24), ("#00070E19", 0.57), ("#C9070E19", 1)) });
        return g;
    }

    public static LinearGradientBrush FadeX() => Lin(0, 0, 1, 0, ("#00000000", 0), ("#FF000000", 0.29));
    public static LinearGradientBrush FadeY(double edge = 0.19) => Lin(0, 1, 0, 0, ("#00000000", 0), ("#FF000000", edge), ("#FF000000", 1 - edge), ("#00000000", 1));

    // one picture layer that can show the whole picture (soft edges) or fill the screen
    public sealed class Wall : Grid
    {
        readonly Border outer = new();
        readonly Border inner = new();
        readonly Image img = new();
        readonly bool framed;

        public Wall(double fadeMs = 320, bool framed = false)
        {
            this.framed = framed;
            IsHitTestVisible = false;
            Opacity = 0;
            Transitions = new Transitions { new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(fadeMs) } };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
            inner.Child = img;
            outer.Child = inner;
            Children.Add(outer);
        }

        public void Show(Avalonia.Media.Imaging.Bitmap? bmp, int fit, double areaHeight, bool visible, double areaWidth = 0)
        {
            img.Source = bmp;
            outer.Width = outer.Height = double.NaN;
            outer.BorderThickness = new Thickness(0);
            if (fit == 1)
            {
                Margin = new Thickness(0);
                img.Stretch = Stretch.UniformToFill;
                outer.OpacityMask = null; inner.OpacityMask = null;
                outer.VerticalAlignment = VerticalAlignment.Stretch; outer.HorizontalAlignment = HorizontalAlignment.Stretch; outer.MaxHeight = double.PositiveInfinity;
            }
            else if (framed)
            {
                if (bmp == null || areaWidth <= 2 || areaHeight <= 2)
                {
                    Opacity = 0;
                    return;
                }

                const double frame = 1;
                const double inset = 12;
                var scale = Math.Min(
                    Math.Max(1, areaWidth - 2 * (inset + frame)) / bmp.PixelSize.Width,
                    Math.Max(1, areaHeight - 2 * (inset + frame)) / bmp.PixelSize.Height);
                outer.Width = bmp.PixelSize.Width * scale + 2 * frame;
                outer.Height = bmp.PixelSize.Height * scale + 2 * frame;
                outer.MaxHeight = double.PositiveInfinity;
                outer.HorizontalAlignment = HorizontalAlignment.Center;
                outer.VerticalAlignment = VerticalAlignment.Center;
                outer.BorderThickness = new Thickness(frame);
                outer.BorderBrush = Ui.B("#526887A2");
                outer.OpacityMask = null;
                inner.OpacityMask = null;
                img.Stretch = Stretch.Uniform;
            }
            else
            {
                Margin = new Thickness(0);
                outer.HorizontalAlignment = HorizontalAlignment.Right;
                img.Stretch = Stretch.Uniform;
                outer.VerticalAlignment = VerticalAlignment.Center;
                outer.MaxHeight = Math.Max(areaHeight * 0.76, 100);
                outer.Margin = new Thickness(0);
                outer.OpacityMask = FadeX();
                inner.OpacityMask = FadeY(0.23);
            }
            Opacity = visible && bmp != null ? (framed && fit != 1 ? 1 : 0.94) : 0;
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

    // set once by the main window: clicking the Mega Hub + logo on any screen opens Tabs
    public static Action? OpenTabs;

    public static Control Header(bool coupled, Control? right, Action? logo = null)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        brand.Children.Add(Mark());
        brand.Children.Add(Ui.Text("Mega Hub +", 22, true));
        var go = logo ?? OpenTabs;
        if (go != null) { brand.Cursor = new Cursor(StandardCursorType.Hand); brand.Background = Brushes.Transparent; brand.PointerPressed += (_, e) => { go(); e.Handled = true; }; }
        g.Children.Add(brand);
        var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Center };
        r.Children.Add(Pill(coupled ? "Couch Mode" : "Desktop Mode"));
        if (right != null) r.Children.Add(right);
        Grid.SetColumn(r, 1);
        g.Children.Add(r);
        return g;
    }
}
