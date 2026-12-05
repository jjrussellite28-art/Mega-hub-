using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Files: a controller-first file browser (Downloads first). Up / Down move, A opens, B goes up a folder, LB / RB change place, X moves to the Recycle Bin (twice), Y shows it in Windows Explorer, Start changes the sort.
public class FilesView : Grid, IKeyHandler
{
    record Place(string Name, string Path, string Glyph);
    record Entry(string Name, string Path, bool Dir, long Size, DateTime When);

    readonly AppSettings s;
    readonly Action back;
    readonly HintBar hints;
    readonly List<Place> places = new();
    readonly StackPanel rail = new() { Spacing = 6 };
    readonly List<Border> railBtns = new();
    readonly StackPanel list = new() { Spacing = 6 };
    readonly ScrollViewer scroll;
    readonly TextBlock pathText = Ui.Text("", 15, false, "#AAFFFFFF");
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    readonly List<Border> rows = new();
    List<Entry> entries = new();
    int place, sel, root;      // root: the folder you started a place in (B stops there)
    bool inRail, byDate = true;
    string? cur;               // current folder ("" = This PC drives)
    string? armed;             // path waiting for a second press (run / delete)
    char armKind;

    static readonly string[] Risky = { ".exe", ".msi", ".bat", ".cmd", ".ps1", ".scr", ".vbs", ".js", ".jar", ".lnk", ".com", ".reg" };

    public FilesView(AppSettings s, Action back, HintBar hints)
    {
        this.s = s; this.back = back; this.hints = hints;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        void P(string n, string p, string g) { if (Directory.Exists(p)) places.Add(new Place(n, p, g)); }
        P("Downloads", Path.Combine(home, "Downloads"), "\uE896");
        P("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "\uE8A5");
        P("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "\uE7F4");
        P("Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "\uEB9F");
        P("Videos", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "\uE714");
        P("Music", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "\uE8D6");
        places.Add(new Place("This PC", "", "\uE977"));

        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var railBox = new Border { Width = 230, Background = Ui.B("#E60A1626"), BorderBrush = Ui.B("#22FFFFFF"), BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(14, 24, 14, 24) };
        var railCol = new DockPanel { LastChildFill = false };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(6, 0, 0, 26), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        brand.Children.Add(GameRowStyle.Mark()); brand.Children.Add(Ui.Text("Mega Hub +", 20, true));
        brand.PointerPressed += (_, e) => { back(); e.Handled = true; };
        DockPanel.SetDock(brand, Dock.Top); railCol.Children.Add(brand);
        for (int i = 0; i < places.Count; i++)
        {
            int idx = i;
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
            var g = PlusParts.Glyph(places[i].Glyph, 18); g.Width = 24; g.TextAlignment = TextAlignment.Center;
            line.Children.Add(g); line.Children.Add(Ui.Text(places[i].Name, 17, true));
            var b = new Border { Padding = new Thickness(14, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Child = line, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerPressed += (_, e) => { GoPlace(idx); e.Handled = true; };
            railBtns.Add(b); rail.Children.Add(b);
        }
        DockPanel.SetDock(rail, Dock.Top); railCol.Children.Add(rail);
        var clock = Ui.Clock(); clock.FontSize = 20; clock.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(clock, Dock.Bottom); railCol.Children.Add(clock);
        railBox.Child = railCol; page.Children.Add(railBox);

        var main = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(40, 26, 56, 60) };
        var head = new StackPanel();
        var title = Ui.Text("Files", 30, true); head.Children.Add(title); pathText.Margin = new Thickness(0, 2, 0, 0); pathText.TextTrimming = TextTrimming.CharacterEllipsis; head.Children.Add(pathText);
        Grid.SetRow(head, 0); main.Children.Add(head);
        scroll = new ScrollViewer { Content = list, Margin = new Thickness(0, 16, 0, 0), VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
        Grid.SetRow(scroll, 1); main.Children.Add(scroll);
        notice.TextWrapping = TextWrapping.Wrap; notice.Margin = new Thickness(4, 8, 0, 0);
        Grid.SetRow(notice, 2); main.Children.Add(notice);
        Grid.SetColumn(main, 1); page.Children.Add(main);
        Children.Add(page);
        GoPlace(0);
        hints.Set(("A", "Enter", "Open"), ("X", "X", "Recycle bin"), ("Y", "Y", "In Explorer"), ("≡", "S", "Sort"), ("B", "Esc", "Back"));
    }

    void GoPlace(int i)
    {
        place = Math.Clamp(i, 0, places.Count - 1); inRail = false; armed = null; notice.Text = "";
        Load(places[place].Path);
    }

    void Load(string path)
    {
        cur = path; sel = 0; armed = null;
        entries = new();
        try
        {
            if (path == "")
                entries = DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => new Entry(d.Name + "  " + d.VolumeLabel, d.RootDirectory.FullName, true, d.TotalSize - d.AvailableFreeSpace, DateTime.MinValue)).ToList();
            else
            {
                var di = new DirectoryInfo(path);
                var dirs = di.EnumerateDirectories().Where(d => (d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).Select(d => new Entry(d.Name, d.FullName, true, 0, d.LastWriteTime));
                var files = di.EnumerateFiles().Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).Select(f => new Entry(f.Name, f.FullName, false, f.Length, f.LastWriteTime));
                entries = (byDate ? dirs.OrderByDescending(d => d.When) : dirs.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                    .Concat(byDate ? files.OrderByDescending(f => f.When) : files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)).ToList();
            }
        }
        catch (Exception ex) { notice.Text = "Could not open that folder: " + ex.Message; }
        Build();
    }

    static string Size(long b) => b >= 1L << 30 ? (b / (double)(1L << 30)).ToString("0.0") + " GB" : b >= 1L << 20 ? (b >> 20) + " MB" : b >= 1024 ? (b >> 10) + " KB" : b + " B";

    static string Glyph(Entry e)
    {
        if (e.Dir) return "\uE8B7";
        var x = Path.GetExtension(e.Name).ToLowerInvariant();
        return x switch { ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp" => "\uEB9F", ".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => "\uE714", ".mp3" or ".flac" or ".wav" or ".ogg" or ".m4a" => "\uE8D6", ".zip" or ".7z" or ".rar" => "\uF012", _ => "\uE8A5" };
    }

    void Build()
    {
        list.Children.Clear(); rows.Clear();
        pathText.Text = (byDate ? "Newest first" : "A to Z") + "   ·   " + (string.IsNullOrEmpty(cur) ? "This PC" : cur);
        int shown = Math.Min(entries.Count, 300);
        for (int i = 0; i < shown; i++)
        {
            int idx = i; var e = entries[i];
            var line = new Grid { ColumnDefinitions = new ColumnDefinitions("40,*,Auto,Auto") };
            var g = PlusParts.Glyph(Glyph(e), 22); g.VerticalAlignment = VerticalAlignment.Center; line.Children.Add(g);
            var n = Ui.Text(e.Name, 18, true); n.TextTrimming = TextTrimming.CharacterEllipsis; n.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(n, 1); line.Children.Add(n);
            var sz = Ui.Text(e.Dir && cur != "" ? "" : Size(e.Size), 14, false, "#BBFFFFFF"); sz.Margin = new Thickness(16, 0); sz.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(sz, 2); line.Children.Add(sz);
            var wh = Ui.Text(e.When == DateTime.MinValue ? "" : e.When.ToString("MMM d, yyyy"), 14, false, "#99FFFFFF"); wh.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(wh, 3); line.Children.Add(wh);
            var b = new Border { Padding = new Thickness(16, 10), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = line, Cursor = new Cursor(StandardCursorType.Hand) };
            b.PointerEntered += (_, _) => { sel = idx; inRail = false; Paint(); };
            b.PointerPressed += (_, ev) => { sel = idx; inRail = false; Act(); ev.Handled = true; };
            rows.Add(b); list.Children.Add(b);
        }
        if (entries.Count == 0) list.Children.Add(Ui.Text("This folder is empty.", 18, false, "#CCFFFFFF"));
        if (entries.Count > shown) list.Children.Add(Ui.Text("Showing the first " + shown + " of " + entries.Count + ". Use Sort or open a folder to see the rest.", 14, false, "#99FFFFFF"));
        Paint();
    }

    void Paint()
    {
        for (int i = 0; i < railBtns.Count; i++)
        {
            bool on = inRail && i == place, here = i == place;
            railBtns[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B(here ? "#55265888" : "#00000000");
            railBtns[i].BorderBrush = Ui.B(on ? "#79BDFF" : here ? "#5579BDFF" : "#00FFFFFF");
        }
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = !inRail && i == sel;
            rows[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            rows[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            rows[i].BoxShadow = on ? BoxShadows.Parse("0 0 16 2 #409AFF88") : default;
        }
        if (!inRail && sel < rows.Count) rows[sel].BringIntoView();
    }

    void Act()
    {
        if (sel >= entries.Count || sel >= rows.Count) return;
        var e = entries[sel];
        if (e.Dir) { notice.Text = ""; Load(e.Path); return; }
        var ext = Path.GetExtension(e.Name).ToLowerInvariant();
        if (Risky.Contains(ext) && !(armed == e.Path && armKind == 'r')) { armed = e.Path; armKind = 'r'; notice.Text = e.Name + " is a program or script. Press A again to run it, only if you trust it."; return; }
        armed = null;
        try { Process.Start(new ProcessStartInfo(e.Path) { UseShellExecute = true }); notice.Text = "Opened " + e.Name + "."; }
        catch (Exception ex) { notice.Text = "Could not open it: " + ex.Message; }
    }

    void Recycle()
    {
        if (sel >= entries.Count || string.IsNullOrEmpty(cur)) return;
        var e = entries[sel];
        if (!(armed == e.Path && armKind == 'd')) { armed = e.Path; armKind = 'd'; notice.Text = "Press X again to move " + e.Name + " to the Recycle Bin."; return; }
        armed = null;
        try
        {
            if (e.Dir) Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(e.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            else Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(e.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            var keep = sel; Load(cur!); sel = Math.Min(keep, Math.Max(0, rows.Count - 1)); Paint();
            notice.Text = e.Name + " moved to the Recycle Bin. You can restore it from there.";
        }
        catch (Exception ex) { notice.Text = "Could not move it: " + ex.Message; }
    }

    void Up()
    {
        var start = places[place].Path;
        if (string.IsNullOrEmpty(cur) || string.Equals(cur.TrimEnd('\\'), start.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) { back(); return; }
        var parent = Path.GetDirectoryName(cur.TrimEnd('\\'));
        if (string.IsNullOrEmpty(parent)) { Load(""); return; }   // a drive's top: back to the drive list
        Load(parent);
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { if (inRail) back(); else Up(); return; }
        if (key == Key.PageDown) { GoPlace((place + 1) % places.Count); return; }
        if (key == Key.PageUp) { GoPlace((place + places.Count - 1) % places.Count); return; }
        if (key == Key.S) { byDate = !byDate; Load(cur ?? ""); return; }
        if (inRail)
        {
            if (key == Key.Down) { place = Math.Min(places.Count - 1, place + 1); GoPlaceKeepRail(); }
            else if (key == Key.Up) { place = Math.Max(0, place - 1); GoPlaceKeepRail(); }
            else if (key == Key.Right || key == Key.Enter) { inRail = false; Paint(); }
            return;
        }
        if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else if (key == Key.Down) sel = Math.Min(Math.Max(0, rows.Count - 1), sel + 1);
        else if (key == Key.Left) { inRail = true; Paint(); return; }
        else if (key == Key.Enter || key == Key.Space) { Act(); return; }
        else if (key == Key.X) { Recycle(); return; }
        else if (key == Key.Y) { Explorer(); return; }
        else return;
        armed = null; notice.Text = notice.Text.StartsWith("Press") ? "" : notice.Text;
        Paint();
    }

    void GoPlaceKeepRail() { Load(places[place].Path); inRail = true; Paint(); }

    void Explorer()
    {
        try
        {
            if (sel < entries.Count && !entries[sel].Dir && !string.IsNullOrEmpty(cur)) Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + entries[sel].Path + "\"") { UseShellExecute = true });
            else if (!string.IsNullOrEmpty(cur)) Process.Start(new ProcessStartInfo("explorer.exe", "\"" + cur + "\"") { UseShellExecute = true });
        }
        catch { }
    }
}
