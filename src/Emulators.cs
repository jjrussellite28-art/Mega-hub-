using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace MegaHubPlus;

// One emulator on the Emulators page. Url is the project's own official site (null = made by other people, you install it yourself).
public record Emu(string Id, string Name, string Sub, string Group, string? Url, string[] Exe, string? Repo = null);

public static class EmuCatalog
{
    public static readonly Emu[] All =
    {
        new("retroarch", "RetroArch", "Many older systems", "RetroArch", "https://www.retroarch.com/?page=platforms", new[] { "retroarch.exe" }),
        new("libretro", "Libretro", "Cores for RetroArch", "RetroArch", "https://www.libretro.com/", Array.Empty<string>()),
        new("duckstation", "DuckStation", "PlayStation 1", "PlayStation", "https://www.duckstation.org/", new[] { "duckstation*.exe" }, "stenzek/duckstation"),
        new("pcsx2", "PCSX2", "PlayStation 2", "PlayStation", "https://pcsx2.net/downloads", new[] { "pcsx2*.exe" }),
        new("rpcs3", "RPCS3", "PlayStation 3", "PlayStation", "https://rpcs3.net/download", new[] { "rpcs3.exe" }),
        new("shadps4", "shadPS4", "PlayStation 4 (varies by game)", "PlayStation", "https://shadps4.net/", new[] { "shadps4*.exe" }, "shadps4-emu/shadPS4"),
        new("ppsspp", "PPSSPP", "PlayStation Portable", "PlayStation", "https://www.ppsspp.org/download", new[] { "ppsspp*.exe" }),
        new("vita3k", "Vita3K", "PlayStation Vita", "PlayStation", "https://vita3k.org/", new[] { "vita3k*.exe" }, "Vita3K/Vita3K"),
        new("xemu", "xemu", "Original Xbox", "Xbox", "https://xemu.app/", new[] { "xemu.exe" }, "xemu-project/xemu"),
        new("xenia", "Xenia", "Xbox 360", "Xbox", "https://xenia.jp/", new[] { "xenia*.exe" }),
        new("windurango", "WinDurango", "Xbox One (experimental)", "Xbox", null, new[] { "windurango*.exe" }),
        new("mesen", "Mesen", "NES and more", "Nintendo", "https://www.mesen.ca/", new[] { "mesen*.exe" }, "SourMesen/Mesen2"),
        new("bsnes", "bsnes", "Super Nintendo", "Nintendo", "https://bsnes.org/", new[] { "bsnes*.exe" }, "bsnes-emu/bsnes"),
        new("project64", "Project64", "Nintendo 64", "Nintendo", "https://www.pj64-emu.com/", new[] { "project64*.exe" }),
        new("dolphin", "Dolphin", "GameCube / Wii", "Nintendo", "https://dolphin-emu.org/download/", new[] { "dolphin.exe" }),
        new("cemu", "Cemu", "Wii U", "Nintendo", "https://cemu.info/", new[] { "cemu.exe" }, "cemu-project/Cemu"),
        new("eden", "Eden", "Switch (community-made)", "Nintendo", null, new[] { "eden*.exe" }),
        new("mgba", "mGBA", "Game Boy / Color / Advance", "Nintendo", "https://mgba.io/downloads.html", new[] { "mgba*.exe" }),
        new("melonds", "melonDS", "Nintendo DS / DSi", "Nintendo", "https://melonds.kuribo64.net/downloads.php", new[] { "melonds*.exe" }, "melonDS-emu/melonDS"),
        new("azahar", "Azahar", "Nintendo 3DS (community-made)", "Nintendo", null, new[] { "azahar*.exe" }),
        new("flycast", "Flycast", "Dreamcast / arcade", "Sega, arcade and classic", "https://flycast.github.io/", new[] { "flycast*.exe" }, "flyinghead/flycast"),
        new("mednafen", "Mednafen", "Saturn and more", "Sega, arcade and classic", "https://mednafen.github.io/", new[] { "mednafen*.exe" }),
        new("ares", "ares", "Many classic systems", "Sega, arcade and classic", "https://ares-emu.net/", new[] { "ares.exe" }, "ares-emulator/ares"),
        new("mame", "MAME", "Arcade machines", "Sega, arcade and classic", "https://www.mamedev.org/release.html", new[] { "mame*.exe" }),
        new("finalburn-neo", "FinalBurn Neo", "Arcade", "Sega, arcade and classic", "https://github.com/finalburnneo/FBNeo/releases", new[] { "fbneo*.exe", "fbn*.exe" }),
        new("supermodel", "Supermodel", "Sega Model 3 arcade", "Sega, arcade and classic", "https://www.supermodel3.com/", new[] { "supermodel*.exe" }),
        new("dosbox-staging", "DOSBox Staging", "DOS games", "Classic PC games", "https://www.dosbox-staging.org/", new[] { "dosbox*.exe" }, "dosbox-staging/dosbox-staging"),
        new("scummvm", "ScummVM", "Classic adventure games", "Classic PC games", "https://www.scummvm.org/downloads/", new[] { "scummvm.exe" }),
        new("stella", "Stella", "Atari 2600", "More classic systems", "https://stella-emu.github.io/", new[] { "stella*.exe" }),
        new("vice", "VICE", "Commodore 64", "More classic systems", "https://vice-emu.sourceforge.io/", new[] { "x64sc.exe", "x64*.exe", "vice*.exe" }),
        new("winuae", "WinUAE", "Amiga", "More classic systems", "https://www.winuae.net/", new[] { "winuae*.exe" }),
        new("openmsx", "openMSX", "MSX computers", "More classic systems", "https://openmsx.org/", new[] { "openmsx*.exe" }),
        new("86box", "86Box", "Old IBM-compatible PCs", "More classic systems", "https://86box.net/", new[] { "86box.exe" }),
        new("snes9x", "Snes9x", "Super Nintendo", "More classic systems", "https://www.snes9x.com/", new[] { "snes9x*.exe" }),
        new("sameboy", "SameBoy", "Game Boy / Color", "More classic systems", "https://sameboy.github.io/", new[] { "sameboy*.exe" }, "LIJI32/SameBoy"),
        new("desmume", "DeSmuME", "Nintendo DS", "More classic systems", "https://desmume.org/", new[] { "desmume*.exe" }),
        new("redream", "redream", "Dreamcast", "More classic systems", "https://redream.io/", new[] { "redream*.exe" }),
    };

    // how each emulator is told which game to open ({0} = the game file)
    public static string Args(string id) => id switch
    {
        "pcsx2" => "-batch -- \"{0}\"", "dolphin" => "-b -e \"{0}\"", "cemu" => "-f -g \"{0}\"", "xemu" => "-dvd_path \"{0}\"", _ => "\"{0}\"",
    };

    // game files by ending (the ending alone says which system), and the ones that need a hint from the folder name (disc images)
    static readonly Dictionary<string, string> RomExt = new()
    {
        [".nes"] = "mesen", [".fds"] = "mesen", [".sfc"] = "bsnes", [".smc"] = "bsnes", [".gb"] = "sameboy", [".gbc"] = "sameboy", [".gba"] = "mgba", [".nds"] = "melonds",
        [".z64"] = "project64", [".n64"] = "project64", [".v64"] = "project64", [".gcm"] = "dolphin", [".rvz"] = "dolphin", [".wbfs"] = "dolphin", [".gcz"] = "dolphin",
        [".pbp"] = "ppsspp", [".cso"] = "ppsspp", [".wud"] = "cemu", [".wux"] = "cemu", [".rpx"] = "cemu", [".cdi"] = "flycast", [".gdi"] = "flycast", [".xiso"] = "xemu", [".a26"] = "stella",
    };
    static readonly string[] DiscExt = { ".iso", ".cue", ".chd" };
    static readonly (string word, string id)[] DiscHints =
    {
        ("wii u", "cemu"), ("wiiu", "cemu"), ("ps2", "pcsx2"), ("playstation 2", "pcsx2"), ("playstation2", "pcsx2"), ("psx", "duckstation"), ("ps1", "duckstation"), ("playstation 1", "duckstation"), ("psone", "duckstation"),
        ("psp", "ppsspp"), ("gamecube", "dolphin"), ("wii", "dolphin"), ("xbox", "xemu"), ("dreamcast", "flycast"),
    };
    // which emulator plays this file (null = not a game file, or a disc image with no hint)
    public static string? EmuFor(string file)
    {
        var ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
        if (RomExt.TryGetValue(ext, out var id)) return id;
        if (!DiscExt.Contains(ext)) return null;
        var path = file.ToLowerInvariant().Replace('\\', '/');
        foreach (var (w, e) in DiscHints) if (path.Contains(w)) return e;
        return null;
    }

    static List<string>? exes;
    // every program file in the places emulators are usually put (read once; portable emulators are found too)
    static List<string> Exes()
    {
        if (exes != null) return exes;
        var l = new List<string>();
        var roots = new List<string>();
        void Add(string? p) { if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) roots.Add(p); }
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"));
        Add(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        Add(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
        Add(@"C:\Emulators"); Add(@"D:\Emulators"); Add(@"C:\Games\Emulators");
        Add(System.IO.Path.Combine(home, "Emulators")); Add(System.IO.Path.Combine(home, "Documents", "Emulators")); Add(System.IO.Path.Combine(home, "Desktop", "Emulators")); Add(System.IO.Path.Combine(home, "Downloads"));
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 3 };
        foreach (var r in roots)
        {
            try { l.AddRange(Directory.EnumerateFiles(r, "*.exe", opts).Where(f => !System.IO.Path.GetFileName(f).StartsWith("unins", StringComparison.OrdinalIgnoreCase))); } catch { }
        }
        return exes = l;
    }

    // where this emulator is on the PC (null = not found)
    public static string? Find(Emu e)
    {
        if (e.Exe.Length == 0) return null;
        try
        {
            var all = Exes();
            foreach (var pat in e.Exe)
            {
                var rx = new Regex("^" + Regex.Escape(pat).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);
                var hit = all.FirstOrDefault(f => rx.IsMatch(System.IO.Path.GetFileName(f)));
                if (hit != null) return hit;
            }
            var reg = AppShelf.Find(new ShelfEntry { Id = e.Id, Name = e.Name });
            if (reg != null && reg.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return reg.Path;
        }
        catch (Exception ex) { AppLog.Write("emu find " + e.Name + ": " + ex.Message); }
        return null;
    }

    // Download / Update from the project's own GitHub releases page (a plain .zip for Windows), unpacked into its own folder. Returns a message for the screen.
    public static async Task<string> Download(Emu e)
    {
        if (e.Repo == null) return e.Url != null ? "Mega Hub + cannot download " + e.Name + " by itself: its official site has the file. Press A to open the site." : e.Name + " is made by other people. Install it yourself.";
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus");
            using var doc = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/" + e.Repo + "/releases?per_page=8"));
            string? url = null, file = null, tag = null; long size = 0;
            foreach (var rel in doc.RootElement.EnumerateArray())
            {
                if (rel.TryGetProperty("draft", out var dr) && dr.GetBoolean()) continue;
                var best = rel.GetProperty("assets").EnumerateArray()
                    .Select(a => (name: a.GetProperty("name").GetString() ?? "", url: a.GetProperty("browser_download_url").GetString() ?? "", size: a.GetProperty("size").GetInt64()))
                    .Where(a => a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(a.name, "win", RegexOptions.IgnoreCase) && !Regex.IsMatch(a.name, "arm|linux|mac|android|debug|symbol|source|src|pdb|appimage", RegexOptions.IgnoreCase))
                    .OrderByDescending(a => Regex.IsMatch(a.name, "x64|x86_64|64", RegexOptions.IgnoreCase) ? 1 : 0).ThenBy(a => a.name.Length).FirstOrDefault();
                if (best.url != "" && best.url != null) { url = best.url; file = best.name; size = best.size; tag = rel.GetProperty("tag_name").GetString(); break; }
            }
            if (url == null || file == null) return "Could not find a Windows .zip on " + e.Name + "'s release page. Press A to open its official site instead.";
            var dest = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Emulators", e.Name);
            var tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mhp-" + file);
            await using (var src = await http.GetStreamAsync(url)) await using (var fs = File.Create(tmp)) await src.CopyToAsync(fs);
            Directory.CreateDirectory(dest);
            System.IO.Compression.ZipFile.ExtractToDirectory(tmp, dest, true);
            try { File.Delete(tmp); } catch { }
            exes = null;   // look again
            return e.Name + " " + tag + " (" + (size / 1048576) + " MB, from " + e.Repo + " on GitHub) is ready. Press A to open it.";
        }
        catch (Exception ex) { AppLog.Write("emu download " + e.Name + ": " + ex.Message); return "Could not download " + e.Name + ". Check your internet connection, or press A to open its official site."; }
    }

    public static Bitmap? Badge(string id)
    {
        try { return new Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://MegaHubPlus/Assets/emu/" + id + ".png"))); } catch { return null; }
    }
}

// Games › Emulators: one badge per emulator. A opens it if it is on this PC, otherwise opens its official site. Mega Hub + never includes games, BIOS files or emulator code.
public class EmulatorsView : Grid, IKeyHandler
{
    const double TileW = 200, TileH = 214;
    readonly AppSettings s;
    readonly Action back;
    readonly Action<string> launch;
    readonly List<Border> tiles = new();
    readonly List<Emu> emus = new();
    readonly List<string?> found = new();
    readonly List<TextBlock> status = new();
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden };
    readonly StackPanel host = new() { Spacing = 8 };
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    int sel;

    public EmulatorsView(AppSettings s, Action back, Action<string> launch, HintBar hints)
    {
        this.s = s; this.back = back; this.launch = launch;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, back));
        var title = Ui.Text("Emulators", 30, true); title.Margin = new Thickness(0, 22, 0, 2);
        var sub = Ui.Text("Play older consoles. A opens one that is on this PC; if it is not, A opens its official website. You bring your own games.", 15, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);

        foreach (var grp in EmuCatalog.All.GroupBy(e => e.Group))
        {
            var h = Ui.Text(grp.Key, 20, true, "#69B8FF"); h.Margin = new Thickness(4, 16, 0, 2);
            host.Children.Add(h);
            var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var e in grp) wrap.Children.Add(MakeTile(e));
            host.Children.Add(wrap);
        }
        var credit = Ui.Text("Each emulator is made by its own team and runs on its own. Mega Hub + includes none of their code, games or BIOS files. The pictures are our own badges, not their official logos. See Credits.", 13, false, "#88FFFFFF");
        credit.TextWrapping = TextWrapping.Wrap; credit.Margin = new Thickness(4, 22, 0, 30);
        host.Children.Add(credit);
        scroll.Content = host;
        scroll.Margin = new Thickness(0, 6, 0, 0);
        Grid.SetRow(scroll, 2); page.Children.Add(scroll);
        notice.Margin = new Thickness(4, 8, 0, 0); notice.TextWrapping = TextWrapping.Wrap;
        Grid.SetRow(notice, 3); page.Children.Add(notice);
        Children.Add(page);
        Paint();
        hints.Set(("A", "Enter", "Open"), ("X", "X", "Download / Update"), ("B", "Esc", "Back"));
        _ = Task.Run(() =>
        {
            for (int i = 0; i < emus.Count; i++)
            {
                int idx = i; var p = EmuCatalog.Find(emus[i]);
                Dispatcher.UIThread.Post(() =>
                {
                    found[idx] = p;
                    status[idx].Text = p != null ? "Installed" : emus[idx].Url == null ? "Install it yourself" : "Get it";
                    status[idx].Foreground = Ui.B(p != null ? "#8FE3A6" : "#FFD0A0");
                });
            }
        });
    }

    Border MakeTile(Emu e)
    {
        int idx = tiles.Count;
        var pic = new Image { Source = EmuCatalog.Badge(e.Id), Width = 112, Height = 112, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center };
        RenderOptions.SetBitmapInterpolationMode(pic, BitmapInterpolationMode.HighQuality);
        var name = Ui.Text(e.Name, 19, true); name.HorizontalAlignment = HorizontalAlignment.Center; name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = TileW - 20;
        var what = Ui.Text(e.Sub, 13, false, "#BBFFFFFF"); what.HorizontalAlignment = HorizontalAlignment.Center; what.TextAlignment = TextAlignment.Center; what.TextWrapping = TextWrapping.Wrap; what.MaxWidth = TileW - 20;
        var st = Ui.Text("Checking...", 13, true, "#BBFFFFFF"); st.HorizontalAlignment = HorizontalAlignment.Center;
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 6 };
        col.Children.Add(pic); col.Children.Add(name); col.Children.Add(what); col.Children.Add(st);
        var tile = new Border { Width = TileW, Height = TileH, Margin = new Thickness(0, 0, 14, 14), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
        tile.PointerEntered += (_, _) => { sel = idx; Paint(); };
        tile.PointerPressed += (_, ev) => { sel = idx; Paint(); Activate(); ev.Handled = true; };
        tiles.Add(tile); emus.Add(e); found.Add(null); status.Add(st);
        return tile;
    }

    void Paint()
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            bool on = i == sel;
            tiles[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            tiles[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            tiles[i].BoxShadow = on ? BoxShadows.Parse("0 0 22 3 #409AFF88") : default;
            if (on) tiles[i].BringIntoView();
        }
    }

    void Activate()
    {
        var e = emus[sel];
        var p = found[sel] ?? EmuCatalog.Find(e);
        if (p != null) { found[sel] = p; notice.Text = "Opening " + e.Name + "..."; launch(p); return; }
        if (e.Url == null) { notice.Text = e.Name + " is made by other people and has no official page I can point you to. Install it yourself, then press A to open it."; return; }
        try { Process.Start(new ProcessStartInfo(e.Url) { UseShellExecute = true }); notice.Text = "Opened the official " + e.Name + " website in your browser. Download it from there, then come back and press A. It may take a moment to be found."; }
        catch { notice.Text = "Could not open the website."; }
    }

    async Task Get(int i)
    {
        var e = emus[i];
        notice.Text = e.Repo == null ? "" : (found[i] != null ? "Checking " : "Getting ") + e.Name + " from its official GitHub page...";
        var msg = await EmuCatalog.Download(e);
        Dispatcher.UIThread.Post(() => { notice.Text = msg; var p = EmuCatalog.Find(e); found[i] = p; status[i].Text = p != null ? "Installed" : "Get it"; status[i].Foreground = Ui.B(p != null ? "#8FE3A6" : "#FFD0A0"); });
    }

    // up / down: the tile nearest in the row above or below
    void Vertical(int dir)
    {
        try
        {
            var me = tiles[sel].TranslatePoint(new Point(TileW / 2, TileH / 2), host); if (me == null) return;
            int best = -1; double bd = double.MaxValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                var pt = tiles[i].TranslatePoint(new Point(TileW / 2, TileH / 2), host); if (pt == null) continue;
                double dy = (pt.Value.Y - me.Value.Y) * dir;
                if (dy < TileH * 0.5) continue;
                double d = dy * 4 + Math.Abs(pt.Value.X - me.Value.X);
                if (d < bd) { bd = d; best = i; }
            }
            if (best >= 0) sel = best;
        }
        catch { }
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Enter || key == Key.Space) { Activate(); return; }
        if (key == Key.X) { _ = Get(sel); return; }
        if (key == Key.Right && sel < tiles.Count - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) Vertical(1);
        else if (key == Key.Up) Vertical(-1);
        else return;
        notice.Text = "";
        Paint();
    }
}
