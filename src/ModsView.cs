using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Mods for one single-player game. Mega Hub + only copies the files of a mod you downloaded yourself into the game folder, keeps a backup of everything it replaces, and can undo the last install with one button.
public static class ModManager
{
    public static Action<Game>? Open;   // set by the main window: opens the Mods screen for a game

    public record Log(DateTime When, string Zip, List<string> Added, List<string> Replaced);

    public static string Dir(Game g) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "mod-backups", Regex.Replace(GameRowStyle.Key(g), "[^A-Za-z0-9._-]", "_"));

    // the game's folder, if Mega Hub + knows it and it exists
    public static string? GameDir(Game g)
    {
        if (g.Source != null && g.Source.StartsWith("Emu:")) return null;
        var f = g.Folder;
        if (!string.IsNullOrEmpty(f) && Directory.Exists(f)) return f;
        if (!string.IsNullOrEmpty(g.Exe)) { var d = Path.GetDirectoryName(g.Exe); if (!string.IsNullOrEmpty(d) && Directory.Exists(d)) return d; }
        return null;
    }

    // online anti-cheat found in the game folder: mods there can get an account banned, so installing is refused
    public static string? AntiCheat(string dir)
    {
        try
        {
            var names = new[] { "EasyAntiCheat", "BattlEye", "BEService", "Vanguard", "XIGNCODE", "nProtect", "PunkBuster", "FACEIT" };
            foreach (var e in Directory.EnumerateFileSystemEntries(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 2 }))
            {
                var n = Path.GetFileName(e);
                foreach (var a in names) if (n.Contains(a, StringComparison.OrdinalIgnoreCase)) return a;
            }
        }
        catch { }
        return null;
    }

    // zip files in Downloads from the last 60 days, newest first
    public static List<string> Downloads()
    {
        var l = new List<string>();
        try
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(d))
                l = Directory.EnumerateFiles(d, "*.zip").Select(f => new FileInfo(f)).Where(f => f.LastWriteTime > DateTime.Now.AddDays(-60)).OrderByDescending(f => f.LastWriteTime).Take(14).Select(f => f.FullName).ToList();
        }
        catch { }
        return l;
    }

    public static Log? LastLog(Game g)
    {
        try
        {
            var d = Dir(g); if (!Directory.Exists(d)) return null;
            var last = Directory.EnumerateDirectories(d).OrderByDescending(x => x).FirstOrDefault(x => File.Exists(Path.Combine(x, "log.json")));
            return last == null ? null : JsonSerializer.Deserialize<Log>(File.ReadAllText(Path.Combine(last, "log.json")));
        }
        catch { return null; }
    }

    // copies the zip's files into the game folder (backing up what it replaces). Returns a message.
    public static string Install(Game g, string zip)
    {
        var dir = GameDir(g); if (dir == null) return "Mega Hub + does not know this game's folder.";
        var ac = AntiCheat(dir); if (ac != null) return "Not installed: this game uses online anti-cheat (" + ac + "). Mods can get your account banned, so Mega Hub + will not touch its files.";
        try
        {
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var bk = Path.Combine(Dir(g), stamp); Directory.CreateDirectory(Path.Combine(bk, "files"));
            var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var added = new List<string>(); var replaced = new List<string>();
            using var z = ZipFile.OpenRead(zip);
            var entries = z.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
            if (entries.Count == 0) return "That zip has no files in it.";
            if (entries.Any(e => e.FullName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase)) && !entries.Any(e => e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                return "Not installed: this zip holds a program (.exe / script), not mod files. Run installers yourself only if you trust them.";
            foreach (var e in entries)
            {
                var rel = e.FullName.Replace('/', Path.DirectorySeparatorChar);
                var target = Path.GetFullPath(Path.Combine(dir, rel));
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return "Not installed: the zip tries to write outside the game folder.";   // zip-slip guard
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (File.Exists(target))
                {
                    var save = Path.Combine(bk, "files", rel); Directory.CreateDirectory(Path.GetDirectoryName(save)!);
                    File.Copy(target, save, true); replaced.Add(rel);
                }
                else added.Add(rel);
                e.ExtractToFile(target, true);
            }
            File.WriteAllText(Path.Combine(bk, "log.json"), JsonSerializer.Serialize(new Log(DateTime.Now, Path.GetFileName(zip), added, replaced)));
            return Path.GetFileName(zip) + " installed: " + added.Count + " new file(s), " + replaced.Count + " replaced (backed up). Undo any time on this screen.";
        }
        catch (Exception ex) { AppLog.Write("mod install: " + ex.Message); return "Could not install that mod: " + ex.Message; }
    }

    // puts the game back as it was before the last install
    public static string Undo(Game g)
    {
        var dir = GameDir(g); if (dir == null) return "Mega Hub + does not know this game's folder.";
        try
        {
            var d = Dir(g); if (!Directory.Exists(d)) return "Nothing to undo.";
            var last = Directory.EnumerateDirectories(d).OrderByDescending(x => x).FirstOrDefault(x => File.Exists(Path.Combine(x, "log.json")));
            if (last == null) return "Nothing to undo.";
            var log = JsonSerializer.Deserialize<Log>(File.ReadAllText(Path.Combine(last, "log.json")))!;
            var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var rel in log.Added) { var t = Path.GetFullPath(Path.Combine(dir, rel)); if (t.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(t)) File.Delete(t); }
            foreach (var rel in log.Replaced) { var t = Path.GetFullPath(Path.Combine(dir, rel)); var src = Path.Combine(last, "files", rel); if (t.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(src)) File.Copy(src, t, true); }
            Directory.Delete(last, true);
            return "Undone: " + log.Zip + " removed and the original files are back.";
        }
        catch (Exception ex) { AppLog.Write("mod undo: " + ex.Message); return "Could not undo: " + ex.Message; }
    }
}

public class ModsView : Grid, IKeyHandler
{
    record Row(string Title, string Sub, Action Act);
    readonly Game g;
    readonly Action back;
    readonly StackPanel list = new() { Spacing = 10, MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };
    readonly ScrollViewer scroll;
    readonly List<Border> boxes = new();
    readonly List<Row> rows = new();
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    int sel; string? armed;

    public ModsView(AppSettings s, Game g, Action back, HintBar hints)
    {
        this.g = g; this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, back));
        var title = Ui.Text("Mods: " + g.Title, 30, true); title.Margin = new Thickness(0, 22, 0, 2); title.TextTrimming = TextTrimming.CharacterEllipsis;
        var sub = Ui.Text("For single-player games only. Mods are made by other people: download one yourself, then install it here. Mega Hub + keeps a backup of every file it replaces and can undo it with one button.", 15, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 1000;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);
        scroll = new ScrollViewer { Content = list, Margin = new Thickness(0, 18, 0, 0), VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(scroll, 2); page.Children.Add(scroll);
        notice.TextWrapping = TextWrapping.Wrap; notice.Margin = new Thickness(4, 8, 0, 0);
        Grid.SetRow(notice, 3); page.Children.Add(notice);
        Children.Add(page);
        Build();
        hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Back"));
    }

    static void Web(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { } }

    void Build()
    {
        list.Children.Clear(); boxes.Clear(); rows.Clear();
        var dir = ModManager.GameDir(g);
        if (dir == null)
        {
            var w = Ui.Text(g.Source != null && g.Source.StartsWith("Emu:") ? "Mods are not available for emulator games." : "Mega Hub + does not know where this game is installed, so it cannot install mods for it.", 18, false, "#FFD0A0");
            w.TextWrapping = TextWrapping.Wrap; list.Children.Add(w);
            AddRow(new("Back", "", back));
            Paint(); return;
        }
        var ac = ModManager.AntiCheat(dir);
        if (ac != null)
        {
            var w = new Border { Padding = new Thickness(18, 14), CornerRadius = new CornerRadius(14), Background = Ui.B("#55B03030"), BorderBrush = Ui.B("#AAFF6B6B"), BorderThickness = new Thickness(2), Child = Ui.Text("Online anti-cheat found (" + ac + "). Mods can get your account banned in this game, so installing is switched off here.", 17, true) };
            ((TextBlock)w.Child).TextWrapping = TextWrapping.Wrap; list.Children.Add(w);
        }
        AddRow(new("Find mods on Nexus Mods", "Opens the website in your browser", () => Web("https://www.nexusmods.com/search?keyword=" + Uri.EscapeDataString(g.Title))));
        if (g.AppId != null) AddRow(new("Steam Workshop", "Mods that Steam installs for you", () => Web("https://steamcommunity.com/app/" + g.AppId + "/workshop/")));
        var last = ModManager.LastLog(g);
        if (last != null) AddRow(new("Undo the last mod: " + last.Zip, "Removes the new files and puts the originals back", () => { notice.Text = ModManager.Undo(g); armed = null; Build(); }));
        var zips = ModManager.Downloads();
        var hd = Ui.Text(zips.Count == 0 ? "No mod zip files in your Downloads folder yet. Download a mod (.zip), then come back." : "Your downloaded mods (.zip, last 60 days)", 19, true, "#69B8FF"); hd.Margin = new Thickness(4, 14, 0, 0);
        list.Children.Add(hd);
        foreach (var z in zips)
        {
            var path = z; var name = Path.GetFileName(z);
            AddRow(new(name, ac != null ? "Installing is off for this game" : armed == path ? "Press A again to install into " + g.Title + ". A backup is made." : new FileInfo(z).Length / 1048576 + " MB  ·  press A to install", () =>
            {
                if (ac != null) { notice.Text = "Installing is off: this game uses online anti-cheat (" + ac + ")."; return; }
                if (armed != path) { armed = path; notice.Text = ""; Build(); return; }
                armed = null; notice.Text = ModManager.Install(g, path); Build();
            }));
        }
        AddRow(new("Open the backups folder", "Everything Mega Hub + replaced is kept here", () => { try { var d = ModManager.Dir(g); Directory.CreateDirectory(d); Process.Start(new ProcessStartInfo("explorer.exe", "\"" + d + "\"") { UseShellExecute = true }); } catch { } }));
        Paint();
    }

    void AddRow(Row r)
    {
        int idx = rows.Count;
        var col = new StackPanel { Spacing = 2 };
        var t = Ui.Text(r.Title, 19, true); t.TextTrimming = TextTrimming.CharacterEllipsis; col.Children.Add(t);
        if (r.Sub != "") col.Children.Add(Ui.Text(r.Sub, 14, false, "#BBFFFFFF"));
        var b = new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
        b.PointerEntered += (_, _) => { sel = idx; Paint(); };
        b.PointerPressed += (_, e) => { sel = idx; r.Act(); e.Handled = true; };
        rows.Add(r); boxes.Add(b); list.Children.Add(b);
    }

    void Paint()
    {
        sel = Math.Clamp(sel, 0, Math.Max(0, boxes.Count - 1));
        for (int i = 0; i < boxes.Count; i++)
        {
            bool on = i == sel;
            boxes[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            boxes[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            boxes[i].BoxShadow = on ? BoxShadows.Parse("0 0 18 2 #409AFF88") : default;
        }
        if (boxes.Count > 0) boxes[sel].BringIntoView();
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else if (key == Key.Down) sel = Math.Min(boxes.Count - 1, sel + 1);
        else if ((key == Key.Enter || key == Key.Space) && sel < rows.Count) { rows[sel].Act(); return; }
        else return;
        Paint();
    }
}
