using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// One program or link you can start from Mega Hub +.
public record AppEntry(string Name, string Target, string? Args, string Note, bool Mine);

// Finds your Start menu programs and reads your own list (myapps.json, same format as the old MegaHub).
public static class AppLibrary
{
    sealed class Mine { public string Name { get; set; } = ""; public string Target { get; set; } = ""; public string? Arguments { get; set; } public string? Subtitle { get; set; } }

    public static string ListFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "myapps.json");

    static void EnsureSample()
    {
        try
        {
            if (File.Exists(ListFile)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ListFile)!);
            var sample = new List<Mine>
            {
                new() { Name = "Notepad (example)", Target = "notepad.exe", Subtitle = "Edit myapps.json to add your own" },
                new() { Name = "Website (example)", Target = "https://www.example.com", Subtitle = "Links open in your default browser" },
            };
            File.WriteAllText(ListFile, JsonSerializer.Serialize(sample, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { AppLog.Write("myapps sample: " + ex.Message); }
    }

    public static List<AppEntry> Load()
    {
        var list = new List<AppEntry>();
        EnsureSample();
        list.Add(new AppEntry("Browser", "megahub:browser:https://www.google.com", null, "Built into Mega Hub +", true));
        list.Add(new AppEntry("YouTube", "megahub:browser:https://www.youtube.com", null, "The official site, full window", true));
        list.Add(new AppEntry("Tubi", "megahub:browser:https://tubitv.com", null, "Free movies and TV, full window", true));
        list.Add(new AppEntry("Pluto TV", "megahub:browser:https://pluto.tv", null, "Free live TV, full window", true));
        list.Add(new AppEntry("Twitch", "megahub:browser:https://www.twitch.tv", null, "Live streams, full window", true));
        list.Add(new AppEntry("Game Stream", "megahub:browser:stream:", null, "Share this PC with Moonlight (Sunshine)", true));
        list.Add(new AppEntry("DuckDuckGo", "megahub:browser:https://duckduckgo.com", null, "Private web search", true));
        if (DiscordTools.Installed) list.Add(new AppEntry("Discord", DiscordTools.Exe()!, "--processStart Discord.exe", "Chat and voice (the real app)", true));
        else list.Add(new AppEntry("Discord", "megahub:browser:https://discord.com/app", null, "Discord in the built-in browser", true));
        list.Add(new AppEntry("Browser (default)", "https://www.google.com", null, "Opens your own web browser", true));
        try
        {
            var mine = JsonSerializer.Deserialize<List<Mine>>(File.ReadAllText(ListFile)) ?? new();
            foreach (var m in mine)
                if (!string.IsNullOrWhiteSpace(m.Target))
                    list.Add(new AppEntry(string.IsNullOrWhiteSpace(m.Name) ? m.Target : m.Name, m.Target, m.Arguments, m.Subtitle ?? "My app", true));
        }
        catch (Exception ex) { AppLog.Write("myapps read: " + ex.Message); list.Add(new AppEntry("Could not read your list", "", null, "Check myapps.json for a typo", true)); }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var found = new List<AppEntry>();
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Environment.GetFolderPath(Environment.SpecialFolder.Programs) })
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(root, "*.lnk", opts))
                {
                    var n = Path.GetFileNameWithoutExtension(f);
                    if (n.Contains("uninstall", StringComparison.OrdinalIgnoreCase) || !seen.Add(n)) continue;
                    found.Add(new AppEntry(n, f, null, "App", false));
                }
            }
            catch (Exception ex) { AppLog.Write("start menu: " + ex.Message); }
        }
        list.AddRange(found.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Take(400));
        return list;
    }

    public static bool Launch(AppEntry a)
    {
        if (string.IsNullOrEmpty(a.Target)) return false;
        try
        {
            var psi = new ProcessStartInfo(a.Target) { UseShellExecute = true };
            if (!string.IsNullOrWhiteSpace(a.Args)) psi.Arguments = a.Args;
            Process.Start(psi);
            return true;
        }
        catch (Exception ex) { AppLog.Write("launch " + a.Target + ": " + ex.Message); return false; }
    }
}

// The Apps screen: your own list first, then everything in the Start menu.
public class AppsView : Grid, IKeyHandler, ITopAware
{
    const double TileW = 250, TileH = 84, Gap = 14;
    readonly Action back;
    readonly List<AppEntry> apps;
    readonly List<Border> cards = new();
    readonly WrapPanel wrap = new() { Orientation = Orientation.Horizontal };
    readonly ScrollViewer scroller;
    readonly TextBlock notice = Ui.Text("", 15, false, "#FFD0A0");
    int sel;

    readonly Action<string>? openBrowser;

    readonly AppSettings st;
    readonly bool pinnedOnly;
    readonly Action? choose;   // Home: X opens the full list to pick which apps live here

    public AppsView(AppSettings s, Action back, HintBar hints, Action<string>? openBrowser = null, bool pinnedOnly = false, Action? choose = null)
    {
        this.choose = choose; this.back = back; this.openBrowser = openBrowser; this.st = s; this.pinnedOnly = pinnedOnly;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        apps = AppLibrary.Load();
        if (pinnedOnly) apps = apps.Where(x => s.PinnedApps.Contains(x.Target)).ToList();

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text(pinnedOnly ? "Home" : "Apps", 30, true); title.Margin = new Thickness(0, 22, 0, 4);
        var sub = Ui.Text(pinnedOnly ? (apps.Count == 0 ? "Nothing here yet. Press X to choose the apps you want on Home." : "Your apps. X chooses more apps, Y takes one off.") : "Your own list comes first, then everything in your Start menu. Press X to add an app to Home.", 15, false, "#AAFFFFFF");
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);

        for (int i = 0; i < apps.Count; i++) { int idx = i; var c = Card(apps[i]); c.PointerPressed += (_, e) => { sel = idx; Paint(); Open(); e.Handled = true; }; cards.Add(c); wrap.Children.Add(c); }
        scroller = new ScrollViewer { Margin = new Thickness(0, 18, 0, 0), HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = wrap };
        Grid.SetRow(scroller, 2); page.Children.Add(scroller);
        Grid.SetRow(notice, 3); page.Children.Add(notice);
        Children.Add(page);
        Paint();
        if (pinnedOnly) hints.Set(("A", "Enter", "Open"), ("X", "X", "Choose apps"), ("Y", "Y", "Remove"), ("B", "Esc", "Back"));
        else hints.Set(("A", "Enter", "Open"), ("X", "X", "Add to Home"), ("B", "Esc", "Back"));
    }

    Border Card(AppEntry a)
    {
        var badge = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = Ui.Grad(a.Mine ? "#2E7BD6" : "#3A4A6B", a.Mine ? "#1E3E7A" : "#1B2640"),
            Child = new TextBlock { Text = a.Name.Length > 0 ? a.Name.Substring(0, 1).ToUpperInvariant() : "?", FontSize = 24, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        var name = Ui.Text(a.Name, 17, true); name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = TileW - 100;
        var note = Ui.Text(a.Note, 13, false, "#99FFFFFF"); note.TextTrimming = TextTrimming.CharacterEllipsis; note.MaxWidth = TileW - 100;
        text.Children.Add(name); text.Children.Add(note);
        var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(badge); row.Children.Add(text);
        return new Border { Width = TileW, Height = TileH, Margin = new Thickness(0, 0, Gap, Gap), Padding = new Thickness(14, 0), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = row, Cursor = new Cursor(StandardCursorType.Hand) };
    }

    void Paint()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == sel;
            cards[i].Background = Ui.B(on ? "#F01B3350" : "#CC101C30");
            cards[i].BorderBrush = Ui.B(on ? "#69B8FF" : "#33FFFFFF");
        }
        if (sel < cards.Count) cards[sel].BringIntoView();
    }

    public bool AtTop => sel < Cols;
    int Cols => Math.Max(1, (int)((Bounds.Width - 128 + Gap) / (TileW + Gap)));

    void Open()
    {
        if (sel >= apps.Count) return;
        notice.Text = "";
        if (apps[sel].Target.StartsWith("megahub:browser:")) { openBrowser?.Invoke(apps[sel].Target.Substring(16)); return; }
        if (!AppLibrary.Launch(apps[sel])) notice.Text = "Could not open " + apps[sel].Name + ".";
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (pinnedOnly && key == Key.X && choose != null) { choose(); return; }
        if (apps.Count == 0) return;
        if (key == Key.X || key == Key.Y)   // X picks the apps that go on Home
        {
            var t = apps[sel].Target;
            if (st.PinnedApps.Contains(t)) { st.PinnedApps.Remove(t); notice.Text = pinnedOnly ? "Removed from Home. It comes back when you leave this page." : "Removed from Home."; }
            else { st.PinnedApps.Add(t); notice.Text = apps[sel].Name + " added to Home."; }
            st.Save();
            return;
        }
        int c = Cols;
        if (key == Key.Right && sel < apps.Count - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(apps.Count - 1, sel + c);
        else if (key == Key.Up) sel = Math.Max(0, sel - c);
        else if (key == Key.PageDown) sel = Math.Min(apps.Count - 1, sel + c * 3);
        else if (key == Key.PageUp) sel = Math.Max(0, sel - c * 3);
        else if (key == Key.Enter || key == Key.Space) { Open(); return; }
        else return;
        Paint();
    }
}
