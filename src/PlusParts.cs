using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Pieces shared by the Library and Poster layouts.
static class PlusParts
{
    public static readonly FontFamily Icons = new("Segoe MDL2 Assets, Segoe Fluent Icons");
    public static readonly string[] Sources = { "Steam", "Epic Games", "GOG", "Added by you" };

    public static string SourceOf(Game g) => g.Source ?? (g.AppId != null ? "Steam" : "Added by you");
    public static string Letter(Game g) => SourceOf(g) switch { "Steam" => "S", "Epic Games" => "E", "GOG" => "G", _ => "+" };
    static string SourceColor(Game g) => SourceOf(g) switch { "Steam" => "#1B4F7A", "Epic Games" => "#2A2D33", "GOG" => "#5B2A7A", _ => "#245C4E" };
    public static bool IsFav(AppSettings s, Game g) => s.Favorites.Contains(GameRowStyle.Key(g));

    public static TextBlock Glyph(string g, double size, string color = "#FFFFFF") => new()
    {
        Text = g, FontFamily = Icons, FontSize = size, Foreground = Ui.B(color),
        VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
    };

    public static Border Badge(Game g, double size) => new()
    {
        Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.22), Background = Ui.B(SourceColor(g)),
        BorderBrush = Ui.B("#44FFFFFF"), BorderThickness = new Thickness(1),
        Child = new TextBlock { Text = Letter(g), FontSize = size * 0.46, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
    };

    // the picture, or the usual fallback (the game's two colours with its name) when there is none
    public static Border Art(Game g, string? path, double radius)
    {
        var b = new Border { CornerRadius = new CornerRadius(radius), ClipToBounds = true };
        var brush = GameLibrary.ArtBrush(path);
        if (brush != null) { b.Background = brush; return b; }
        b.Background = Ui.Grad(g.C1, g.C2);
        b.Child = new TextBlock
        {
            Text = g.Title, FontSize = 24, FontWeight = FontWeight.Bold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14),
        };
        return b;
    }

    public static string[] FilterNames()
    {
        var l = new List<string> { "All games", "Favorites" };
        if (GameLibrary.Games.Any(g => PlayData.Last(g) != null)) l.Add("Recently played");
        foreach (var s in Sources) if (GameLibrary.Games.Any(g => SourceOf(g) == s)) l.Add(s);
        return l.ToArray();
    }

    public static Game[] Filter(AppSettings st, string f, string q)
    {
        IEnumerable<Game> src = GameLibrary.Games;
        if (f == "Recently played")
        {
            var recent = src.Where(g => PlayData.Last(g) != null);
            if (q.Length > 0) recent = recent.Where(g => g.Title.Contains(q, StringComparison.OrdinalIgnoreCase));
            return recent.OrderByDescending(g => PlayData.Last(g)).Take(30).ToArray();
        }
        if (f == "Favorites") src = src.Where(g => IsFav(st, g));
        else if (f != "All games") src = src.Where(g => SourceOf(g) == f);
        if (q.Length > 0) src = src.Where(g => g.Title.Contains(q, StringComparison.OrdinalIgnoreCase));
        return src.OrderBy(g => IsFav(st, g) ? 0 : 1).ToArray();
    }

    // "Controller connected" with a green pad; only shown while one is plugged in
    public static Control PadStatus(Control owner)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Glyph("", 24, "#3DDC84"));
        sp.Children.Add(Ui.Text("Controller connected", 16, false, "#E6FFFFFF"));
        void Upd() => sp.IsVisible = LookBase.PadOn();
        Upd();
        DispatcherTimer? t = null;
        owner.AttachedToVisualTree += (_, _) => { t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += (_, _) => Upd(); t.Start(); };
        owner.DetachedFromVisualTree += (_, _) => { t?.Stop(); t = null; };
        return sp;
    }

    public static Border PillButton(string text, string glyph, bool primary, bool white = false)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Center };
        string fg = primary && white ? "#0B1220" : "#FFFFFF";
        if (glyph != "") row.Children.Add(Glyph(glyph, 20, fg));
        row.Children.Add(Ui.Text(text, 21, true, fg));
        return new Border
        {
            Padding = new Thickness(30, 13), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand),
            Background = Ui.B(primary ? (white ? "#FFFFFF" : "#1FB2F5") : "#CC152238"),
            BorderBrush = Ui.B(primary ? (white ? "#FFFFFF" : "#7FD8FF") : "#556B8CAF"),
        };
    }

    public static void Focus(Border b, bool on, bool primary)
    {
        if (on) { b.BorderBrush = Brushes.White; b.BoxShadow = BoxShadows.Parse("0 0 22 3 #AA4DC8FF"); }
        else { b.BorderBrush = Ui.B(primary ? "#7FD8FF" : "#556B8CAF"); b.BoxShadow = default; }
    }
}

// Search with the on-screen keyboard: type on a keyboard, or use the controller.
sealed class SearchPanel : Border
{
    public readonly TextBox Box = new() { Watermark = "Search your library", FontSize = 20, MinWidth = 420, Padding = new Thickness(14, 10) };
    readonly OskPanel osk;
    public Action? Closed, Changed;
    public bool IsOpen => IsVisible;

    public SearchPanel()
    {
        IsVisible = false;
        Padding = new Thickness(16); CornerRadius = new CornerRadius(16); Background = Ui.B("#F00A1426"); BorderBrush = Ui.B("#6669B8FF"); BorderThickness = new Thickness(1);
        HorizontalAlignment = HorizontalAlignment.Left;
        var col = new StackPanel { Spacing = 4 };
        col.Children.Add(Box);
        osk = new OskPanel(Box, () => Close(false), () => Close(true));
        col.Children.Add(osk);
        Child = col;
        Box.TextChanged += (_, _) => Changed?.Invoke();
        Box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Close(false); }
            else if (e.Key == Key.Escape) { e.Handled = true; Close(true); }
        };
    }

    public void Show() { IsVisible = true; Dispatcher.UIThread.Post(() => Box.Focus()); }

    void Close(bool clear)
    {
        if (clear) Box.Text = "";
        IsVisible = false;
        Closed?.Invoke();
    }

    public void OnKey(Key k) => osk.OnKey(k);
}

// When each Steam game was last played, read once from Steam's own file for the signed-in account.
static class PlayData
{
    static Dictionary<string, DateTime>? cache;

    public static void Reset() => cache = null;

    static Dictionary<string, DateTime> Load()
    {
        var d = new Dictionary<string, DateTime>();
        try
        {
            var steam = GameLibrary.SteamPath();
            if (steam == null) return d;
            var users = Path.Combine(steam, "userdata");
            if (!Directory.Exists(users)) return d;
            foreach (var f in Directory.EnumerateFiles(users, "localconfig.vdf", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(f);
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "\"(\\d+)\"\\s*\\{([^{}]*)\\}"))
                {
                    var lp = System.Text.RegularExpressions.Regex.Match(m.Groups[2].Value, "\"LastPlayed\"\\s+\"(\\d+)\"");
                    if (!lp.Success || !long.TryParse(lp.Groups[1].Value, out var secs) || secs <= 0) continue;
                    var when = DateTimeOffset.FromUnixTimeSeconds(secs).LocalDateTime;
                    if (!d.TryGetValue(m.Groups[1].Value, out var old) || when > old) d[m.Groups[1].Value] = when;
                }
            }
        }
        catch (Exception ex) { AppLog.Write("play data: " + ex.Message); }
        return d;
    }

    public static DateTime? Last(Game g)
    {
        if (g.AppId == null) return null;
        cache ??= Load();
        return cache.TryGetValue(g.AppId, out var t) ? t : null;
    }

    public static string Ago(DateTime t)
    {
        int days = (int)(DateTime.Now.Date - t.Date).TotalDays;
        if (days <= 0) return "today";
        if (days == 1) return "yesterday";
        if (days < 14) return days + " days ago";
        if (days < 60) return days / 7 + " weeks ago";
        if (days < 365) return days / 30 + " months ago";
        return t.ToString("MMM d, yyyy");
    }
}
