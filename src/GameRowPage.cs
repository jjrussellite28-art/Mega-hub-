using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// The page of one game in the Game Row layout: big picture, title, description, Play / Settings / Info.
public class GameRowPage : Grid, IKeyHandler, ITopAware
{
    readonly Game g;
    readonly AppSettings s;
    readonly Action back;
    readonly string accent, light, ambient;
    readonly List<(Border box, Action act)> items = new();
    readonly TextBlock genre, desc, notice;
    readonly StackPanel settingsPanel = new() { IsVisible = false };
    readonly StackPanel infoPanel = new() { IsVisible = true };
    readonly StackPanel fixPanel = new() { IsVisible = false };
    readonly Border fixOverlay = new() { IsVisible = false, ZIndex = 50, Background = new SolidColorBrush(Color.Parse("#B3000000")) };
    readonly TextBlock fixNote = Ui.Text("", 14, false, "#FFD479");
    int fixFrom, fixTo, fixBtnIdx;
    readonly GameRowStyle.Wall wall = new(0);
    readonly Border fitBtn;
    readonly TextBlock fitText;
    Border? cover;
    int sel = 0;   // Play
    int fit;
    string? wallPath;
    WebViewHost? trailer;
    string? trailerUrl;
    bool trailerStarted, trailerOff;
    Avalonia.Threading.DispatcherTimer? trailerTimer;
    readonly Action backTo;

    public GameRowPage(Game g, AppSettings s, Action back, HintBar hints)
    {
        this.g = g; this.s = s; this.back = back; backTo = back;
        (accent, light, ambient) = GameRowStyle.Tone(g);
        // the sharp 16:9 picture from the game database is preferred when we have it
        wallPath = GameRowStyle.WallPath(g);
        var bmp = GameLibrary.LoadBitmap(wallPath);
        // wide pictures fill the screen by default, so they are not shown as a squashed strip; a saved choice wins
        fit = s.GameFit.TryGetValue(GameRowStyle.Key(g), out var f) ? f : (bmp != null && bmp.PixelSize.Height > 0 && (double)bmp.PixelSize.Width / bmp.PixelSize.Height >= 1.4 ? 1 : 0);
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(ambient));

        // picture
        Children.Add(wall);
        wall.Show(bmp, fit, 760, true);
        Opacity = 1;
        SizeChanged += (_, _) => wall.Show(bmp, fit, Bounds.Height, true);
        if (bmp == null && GameLibrary.LoadBitmap(g.CoverPath) is { } cv)
        {
            // no wide picture: the cover sits on the right, whole
            var im = new Image { Source = cv, Stretch = Stretch.Uniform, MaxHeight = 520, Margin = new Thickness(0, 0, 90, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.95 };
            Children.Add(im);
        }
        Children.Add(GameRowStyle.Scrims(true));

        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));

        var copy = new StackPanel { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        genre = Ui.Text("", 15, true, accent);
        genre.Margin = new Thickness(0, 0, 0, 8);
        var title = Ui.Text(g.Title, 52, true); title.TextWrapping = TextWrapping.Wrap; title.LineHeight = 54; title.MaxWidth = 640;
        desc = Ui.Text("", 17, false, "#E4EFFF"); desc.TextWrapping = TextWrapping.Wrap; desc.MaxWidth = 520; desc.LineHeight = 26; desc.Margin = new Thickness(0, 16, 0, 0);
        notice = Ui.Text("", 15, false, "#EAF2FF"); notice.Margin = new Thickness(0, 14, 0, 0); notice.TextWrapping = TextWrapping.Wrap; notice.IsVisible = false;
        var lg = GameLibrary.LoadBitmap(g.LogoPath);
        var srcLabel = g.AppId != null ? "STEAM" : g.Folder != null && g.Folder.Contains("Epic", StringComparison.OrdinalIgnoreCase) ? "EPIC GAMES" : g.Exe != null ? "ADDED BY YOU" : "";
        var pageBadge = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 4), HorizontalAlignment = HorizontalAlignment.Left, BorderThickness = new Thickness(1), BorderBrush = Ui.B("#668BC4FF"), Background = Ui.B("#CC1B2838"), Margin = new Thickness(0, 0, 0, 10), IsVisible = srcLabel != "" };
        var pageIcon = new Image { Width = 20, Height = 20, IsVisible = false };
        try
        {
            var nm = srcLabel == "STEAM" ? "steam" : srcLabel == "EPIC GAMES" ? "epic" : "";
            var ip = nm == "" ? null : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "store-icons", nm + ".png");
            if (ip != null && File.Exists(ip) && GameLibrary.LoadBitmap(ip) is { } ic) { pageIcon.Source = ic; pageIcon.IsVisible = true; }
        }
        catch { }
        pageBadge.Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { pageIcon, Ui.Text(srcLabel, 15, true, "#E6F1FF") } };
        copy.Children.Add(pageBadge);
        copy.Children.Add(genre);
        if (lg != null) copy.Children.Add(new Image { Source = lg, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, MaxHeight = 200, MaxWidth = 620 });
        else copy.Children.Add(title);
        copy.Children.Add(desc);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 24, 0, 0) };
        var play = Button("Play", true, () =>
        {
            if (GameLibrary.Launch(g)) { if (g.Exe != null || g.AppId == null || g.Source == "Xbox" || g.Source == "Ubisoft") ShowNotice("Starting " + g.Title + "..."); }
            else ShowNotice("Could not start " + g.Title + ". Check that it is installed.");
        });
        quitBtn = Button("Quit game", false, () =>
        {
            ShowNotice("Closing " + g.Title + "...");
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                await GameLibrary.Quit(g, m => Avalonia.Threading.Dispatcher.UIThread.Post(() => ShowNotice(m)));
                GameLibrary.Running = null;
            });
        });
        quitBtn.IsVisible = false;
        favText = Ui.Text("", 17, true);
        var favBtn = Button("", false, () => ToggleFav());
        favBtn.Child = favText; favText.HorizontalAlignment = HorizontalAlignment.Center; RefreshFav();
        var settingsBtn = Button("Pictures", false, () => TogglePanel(settingsPanel, infoPanel));
        var infoBtn = Button("Info", false, () => TogglePanel(infoPanel, settingsPanel));
        var modsBtn = Button("Mods", false, () => ModManager.Open?.Invoke(g));
        var fixBtn = Button("Fix game", false, () => TogglePanel(fixPanel, null));
        fixBtnIdx = items.Count - 1;
        var trailerBtn = Button("Trailer", false, () =>
        {
            if (trailer != null) { StopTrailer(); return; }   // pressing it again closes the trailer
            if (trailerUrl != null) StartTrailer(); else ShowNotice("No trailer found for this game yet.");
        });
        actions.Children.Add(play); actions.Children.Add(favBtn); actions.Children.Add(quitBtn); actions.Children.Add(settingsBtn); actions.Children.Add(infoBtn); actions.Children.Add(modsBtn); actions.Children.Add(fixBtn); actions.Children.Add(trailerBtn);
        copy.Children.Add(actions);

        // settings panel: background fit
        fitText = Ui.Text("", 16, true);
        fitBtn = new Border { Padding = new Thickness(14, 10), CornerRadius = new CornerRadius(7), Background = Ui.B("#0B1727"), BorderBrush = Ui.B("#807AA7CE"), BorderThickness = new Thickness(1), Child = fitText, Cursor = new Cursor(StandardCursorType.Hand) };
        fitBtn.PointerPressed += (_, e) => { CycleFit(); e.Handled = true; };
        var lab = Ui.Text("Background fit", 15, true); lab.Margin = new Thickness(0, 0, 0, 6);
        settingsPanel.Children.Add(lab); settingsPanel.Children.Add(fitBtn);
        var lab2 = Ui.Text("Pictures: wallpaper and poster", 15, true); lab2.Margin = new Thickness(0, 14, 0, 6);
        settingsPanel.Children.Add(lab2);
        var btnRow = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = 540 };
        void AddBtn(string t, Action a) { var b = Button(t, false, a); b.Margin = new Thickness(0, 0, 8, 8); btnRow.Children.Add(b); }
        AddBtn("Search wallpapers", () => LoadPics(false, null));
        AddBtn("Search posters", () => LoadPics(true, null));
        AddBtn("Other name", () => AskName());
        AddBtn("My wallpaper file", () => _ = PickFile(false));
        AddBtn("My poster file", () => _ = PickFile(true));
        AddBtn("Back to automatic", ResetPics);
        settingsPanel.Children.Add(btnRow);
        wallNote.TextWrapping = TextWrapping.Wrap; wallNote.MaxWidth = 520; settingsPanel.Children.Add(wallNote);
        settingsPanel.Children.Add(wallGrid);
        copy.Children.Add(Panel(settingsPanel));
        copy.Children.Add(Panel(infoPanel));
        fixFrom = items.Count; BuildFix(); fixTo = items.Count;
        fixNote.TextWrapping = TextWrapping.Wrap; fixNote.MaxWidth = 520; fixNote.Margin = new Thickness(0, 10, 0, 0); fixPanel.Children.Add(fixNote);
        fixOverlay.Child = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MinWidth = 600, Padding = new Thickness(32), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), BorderBrush = Ui.B("#79BDFF"), Background = Ui.B("#0E1A30"), Child = fixPanel };
        copy.Children.Add(notice);
        var copyScroll = new ScrollViewer { Content = copy, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetRow(copyScroll, 2);
        page.Children.Add(copyScroll);

        // bottom: cover + source
        var dock = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, VerticalAlignment = VerticalAlignment.Bottom };
        if (GameLibrary.LoadBitmap(g.CoverPath) is { } thumb)
            dock.Children.Add(new Border { Width = 48, Height = 72, CornerRadius = new CornerRadius(6), BorderBrush = Ui.B("#6696B7DC"), BorderThickness = new Thickness(1), ClipToBounds = true, Child = new Image { Source = thumb, Stretch = Stretch.Uniform } });
        var src = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var srcName = g.AppId != null ? "Steam" : g.Folder != null && g.Folder.Contains("Epic", StringComparison.OrdinalIgnoreCase) ? "Epic Games" : g.Exe != null ? "Added by you" : "PC";
        src.Children.Add(Ui.Text(srcName, 16, true)); src.Children.Add(Ui.Text("PC game", 14, false, "#AFC5E3"));
        dock.Children.Add(src);
        Grid.SetRow(dock, 3);
        page.Children.Add(dock);
        copyScroll.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(page);
        Children.Add(fixOverlay);

        // order for the controller: Back, Play, Settings, Info (then the fit button when Settings is open)
        RefreshFit(); FocusRing();
        FillInfo(null);
        genre.Text = "";
        desc.Text = "";
        _ = LoadMeta();
        hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Back"));
    }

    Border Panel(StackPanel inner) => new Border
    {
        Margin = new Thickness(0, 14, 0, 0), Padding = new Thickness(16, 14), MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left,
        Background = Ui.B("#ED0A1729"), BorderBrush = Ui.B(accent), BorderThickness = new Thickness(2, 0, 0, 0), CornerRadius = new CornerRadius(0, 8, 8, 0),
        Child = inner, [!IsVisibleProperty] = inner[!IsVisibleProperty],
    };

    Border Button(string text, bool primary, Action act)
    {
        var b = new Border
        {
            MinWidth = primary ? 145 : 100, Height = 48, Padding = new Thickness(18, 0), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
            BorderBrush = Ui.B(primary ? accent : "#7782ACCF"), Background = Ui.B(primary ? accent : "#ED112339"), Cursor = new Cursor(StandardCursorType.Hand),
            Child = Ui.Text(text, 17, true, primary ? "#07111E" : "#FFFFFF"),
        };
        ((TextBlock)b.Child).HorizontalAlignment = HorizontalAlignment.Center;
        b.PointerPressed += (_, e) => { act(); e.Handled = true; };
        items.Add((b, act));
        return b;
    }

    void FocusRing()
    {
        for (int i = 0; i < items.Count; i++)
        {
            bool on = i == sel;
            items[i].box.BoxShadow = on ? BoxShadows.Parse("0 0 0 3 #89DBFF") : default;
        }
        if (sel < items.Count) items[sel].box.BringIntoView();
        fitBtn.BoxShadow = settingsPanel.IsVisible && sel == items.Count ? BoxShadows.Parse("0 0 0 3 #89DBFF") : default;
    }

    void TogglePanel(StackPanel show, StackPanel? other)
    {
        notice.IsVisible = false;
        if (other != null) other.IsVisible = false;
        if (show != fixPanel) fixPanel.IsVisible = false;
        if (show == fixPanel) { settingsPanel.IsVisible = false; infoPanel.IsVisible = false; }
        show.IsVisible = !show.IsVisible;
        if (show == fixPanel)
        {
            fixOverlay.IsVisible = fixPanel.IsVisible; fixNote.Text = "";
            if (fixPanel.IsVisible) sel = fixFrom; else sel = Math.Min(fixBtnIdx, items.Count - 1);
        }
        FocusRing();
    }

    string? FixExe()
    {
        try
        {
            if (!string.IsNullOrEmpty(g.Exe) && File.Exists(g.Exe)) return g.Exe;
            if (string.IsNullOrEmpty(g.Folder) || !Directory.Exists(g.Folder)) return null;
            return Directory.EnumerateFiles(g.Folder, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(f => { var n = Path.GetFileName(f).ToLowerInvariant(); return !n.StartsWith("unins") && !n.Contains("crash") && !n.Contains("redist") && !n.StartsWith("vc_") && !n.StartsWith("dxsetup"); })
                .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
        }
        catch { return null; }
    }

    void BuildFix()
    {
        var lab = Ui.Text("Fix this game", 15, true); lab.Margin = new Thickness(0, 0, 0, 6);
        fixPanel.Children.Add(lab);
        var row = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = 540 };
        void Add(string t, Action a) { var b = Button(t, false, a); b.Margin = new Thickness(0, 0, 8, 8); row.Children.Add(b); }
        void Steam(string verb, string done)
        {
            if (g.AppId == null) { ShowNotice("This only works for Steam games."); return; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("steam://" + verb + "/" + g.AppId) { UseShellExecute = true }); ShowNotice(done); }
            catch { ShowNotice("Could not reach Steam. Is it installed?"); }
        }
        Add("Verify files", () => Steam("validate", "Steam is checking the game files. Watch Steam for the progress."));
        Add("Run as administrator", () =>
        {
            var exe = FixExe();
            if (exe == null) { ShowNotice("Mega Hub + could not find the game program, so it cannot change this."); return; }
            try
            {
                using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers");
                if (k.GetValue(exe) is string v && v.Contains("RUNASADMIN")) { k.DeleteValue(exe, false); ShowNotice("Run as administrator is now OFF for " + Path.GetFileName(exe) + "."); }
                else { k.SetValue(exe, "~ RUNASADMIN"); ShowNotice("Run as administrator is now ON for " + Path.GetFileName(exe) + ". Press this again to turn it off."); }
            }
            catch { ShowNotice("Could not change this setting."); }
        });
        Add("Open game folder", () =>
        {
            if (string.IsNullOrEmpty(g.Folder) || !Directory.Exists(g.Folder)) { ShowNotice("Mega Hub + does not know where this game is installed."); return; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + g.Folder + "\"") { UseShellExecute = true }); ShowNotice("Opened the game folder."); } catch { ShowNotice("Could not open the folder."); }
        });
        Add("Reinstall", () => Steam("install", "Steam opened the install window. Choose the same drive to repair the game, or uninstall it first for a clean install."));
        fixPanel.Children.Add(row);
        fixPanel.Children.Add(Ui.Text("Verify files and Reinstall use Steam's own tools. Run as administrator fixes many games that will not start; press it again to undo.", 13, false, "#B9CDEA"));
        ((TextBlock)fixPanel.Children[^1]).TextWrapping = TextWrapping.Wrap; ((TextBlock)fixPanel.Children[^1]).MaxWidth = 520;
    }

    Border quitBtn = null!;
    TextBlock favText = null!;
    readonly TextBlock wallNote = Ui.Text("", 14, false, "#B9CDEA");
    readonly WrapPanel wallGrid = new() { Orientation = Orientation.Horizontal, MaxWidth = 540 };

    void RefreshFav() => favText.Text = s.Favorites.Contains(GameRowStyle.Key(g)) ? "★ Favorite" : "☆ Favorite";
    void ToggleFav()
    {
        var k = GameRowStyle.Key(g);
        if (!s.Favorites.Remove(k)) s.Favorites.Add(k);
        s.Save(); RefreshFav();
    }

    void ApplyWall(string path)
    {
        wallPath = path;
        var b = GameLibrary.LoadBitmap(path);
        s.GameFit[GameRowStyle.Key(g)] = 1; fit = 1;
        wall.Show(b, fit, Bounds.Height, true);
    }

    bool picPoster;
    string? picName;
    OskPanel? osk; TextBox? oskBox;
    readonly List<(Border box, Action act)> thumbItems = new();

    // searches SteamGridDB for this game (or any name you type); A picks one, it is saved for this game
    void LoadPics(bool poster, string? name)
    {
        picPoster = poster; picName = name;
        foreach (var t in thumbItems) items.Remove(t);
        thumbItems.Clear(); wallGrid.Children.Clear();
        if (!Sgdb.Configured) { wallNote.Text = "Add your SteamGridDB key in Settings › Accounts & Add-ons to search. You can still use your own file."; return; }
        wallNote.Text = "Searching...";
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            var list = await Sgdb.Pics(g, name, poster);
            var thumbs = new List<(Avalonia.Media.Imaging.Bitmap? bmp, string url)>();
            foreach (var (t, u) in list) { try { using var ms = new MemoryStream(await Sgdb.Bytes(t)); thumbs.Add((new Avalonia.Media.Imaging.Bitmap(ms), u)); } catch { } }
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                wallNote.Text = thumbs.Count == 0 ? "Nothing found. Try Other name, or use your own file." : "A picks one for this game.";
                foreach (var (bm, url) in thumbs)
                {
                    var u2 = url;
                    Action pick = () =>
                    {
                        wallNote.Text = "Saving...";
                        _ = System.Threading.Tasks.Task.Run(async () =>
                        {
                            try { await SavePic(await Sgdb.Bytes(u2), poster); }
                            catch (Exception e) { Avalonia.Threading.Dispatcher.UIThread.Post(() => wallNote.Text = "Could not save it: " + e.Message); }
                        });
                    };
                    var b = new Border { Width = poster ? 80 : 160, Height = poster ? 120 : 56, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderThickness = new Thickness(1), BorderBrush = Ui.B("#807AA7CE"), Child = new Image { Source = bm, Stretch = Stretch.UniformToFill }, Cursor = new Cursor(StandardCursorType.Hand) };
                    b.PointerPressed += (_, e) => { pick(); e.Handled = true; };
                    wallGrid.Children.Add(b); items.Add((b, pick)); thumbItems.Add((b, pick));
                }
            });
        });
    }

    async System.Threading.Tasks.Task SavePic(byte[] bytes, bool poster)
    {
        var f = poster ? GameRowStyle.CustomCover(g) : GameRowStyle.CustomWall(g);
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        await File.WriteAllBytesAsync(f, bytes);
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (poster) { GameLibrary.Reload(); wallNote.Text = "Poster changed. It shows on the Games screen."; }
            else { ApplyWall(f); wallNote.Text = "Wallpaper changed."; }
        });
    }

    async System.Threading.Tasks.Task PickFile(bool poster)
    {
        try
        {
            var top = TopLevel.GetTopLevel(this);
            if (top == null) return;
            var files = await top.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = poster ? "Choose a poster picture" : "Choose a wallpaper picture", AllowMultiple = false, FileTypeFilter = new[] { Avalonia.Platform.Storage.FilePickerFileTypes.ImageAll } });
            if (files.Count == 0) return;
            await using var st = await files[0].OpenReadAsync();
            using var ms = new MemoryStream(); await st.CopyToAsync(ms);
            await SavePic(ms.ToArray(), poster);
        }
        catch (Exception e) { wallNote.Text = "Could not use that file: " + e.Message; }
    }

    void ResetPics()
    {
        try { if (File.Exists(GameRowStyle.CustomWall(g))) File.Delete(GameRowStyle.CustomWall(g)); if (File.Exists(GameRowStyle.CustomCover(g))) File.Delete(GameRowStyle.CustomCover(g)); } catch { }
        GameLibrary.Reload();
        var p = GameRowStyle.WallPath(g);
        if (p != null) ApplyWall(p);
        wallNote.Text = "Back to the automatic pictures.";
    }

    // type another name to search for (for games the database does not recognise)
    void AskName()
    {
        if (osk != null) return;
        oskBox = new TextBox { Text = g.Title, FontSize = 17, MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        osk = new OskPanel(oskBox, () => { var n = oskBox!.Text?.Trim(); CloseOsk(); LoadPics(picPoster, n); }, CloseOsk);
        settingsPanel.Children.Add(oskBox); settingsPanel.Children.Add(osk);
    }

    void CloseOsk()
    {
        if (osk != null) settingsPanel.Children.Remove(osk);
        if (oskBox != null) settingsPanel.Children.Remove(oskBox);
        osk = null; oskBox = null;
    }
    Avalonia.Threading.DispatcherTimer? runTimer;
    bool wasRunning;

    // shows "Quit game" only while this game is running, and says "Playing" once it is
    async System.Threading.Tasks.Task PollRunning()
    {
        bool run = await System.Threading.Tasks.Task.Run(() => GameLibrary.IsRunning(g));
        quitBtn.IsVisible = run;
        if (run != wasRunning) AppLog.Write("game running check: " + g.Title + " folder=" + (g.Folder ?? "none") + " running=" + run);
        if (run && !wasRunning && (!notice.IsVisible || notice.Text!.StartsWith("Starting"))) ShowNotice("Playing " + g.Title);
        if (!run && wasRunning && notice.Text!.StartsWith("Playing")) notice.IsVisible = false;
        wasRunning = run;
        if (!run && sel < items.Count && !items[sel].box.IsVisible) { sel = 0; FocusRing(); }
    }

    void OnLaunchStatus(string m) => Avalonia.Threading.Dispatcher.UIThread.Post(() => ShowNotice(m));
    void ShowNotice(string t) { if (fixOverlay.IsVisible) { fixNote.Text = t; return; } settingsPanel.IsVisible = false; notice.Text = t; notice.IsVisible = true; }

    void RefreshFit() => fitText.Text = fit == 0 ? "Show whole picture" : "Fill screen (crop edges)";

    void CycleFit()
    {
        fit = 1 - fit;
        s.GameFit[GameRowStyle.Key(g)] = fit; s.Save();
        RefreshFit();
        wall.Show(GameLibrary.LoadBitmap(wallPath), fit, Bounds.Height, true);
    }

    // info panel: only the facts that are known
    record Meta(string? Desc, string? Dev, string? Pub, string? Date, string? Genres, string? Esrb);

    void Fact(string label, string? value, Grid grid)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        int r = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var l = Ui.Text(label, 14, false, "#A7BDDE"); l.Margin = new Thickness(0, 4, 14, 0);
        var v = Ui.Text(value, 15, true); v.TextWrapping = TextWrapping.Wrap; v.Margin = new Thickness(0, 4, 0, 0);
        Grid.SetRow(l, r); Grid.SetRow(v, r); Grid.SetColumn(v, 1);
        grid.Children.Add(l); grid.Children.Add(v);
    }

    void FillInfo(Meta? m)
    {
        infoPanel.Children.Clear();
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("150,*") };
        var (last, mins) = GameView.PlayInfo(g);
        if (g.AppId != null)
        {
            var days = last == null ? -1 : (int)(DateTime.Now.Date - last.Value.Date).TotalDays;
            Fact("Last played", last == null ? "Not played" : days == 0 ? "Played today" : days == 1 ? "Yesterday" : last.Value.ToString("MMM d, yyyy"), grid);
            Fact("Time played", mins <= 0 ? "Not played" : mins < 60 ? mins + " min" : (mins / 60) + " h " + (mins % 60) + " min", grid);
        }
        Fact("Developer", m?.Dev, grid); Fact("Publisher", m?.Pub, grid); Fact("PC release", m?.Date, grid);
        Fact("Genres", m?.Genres, grid);
        if (m?.Esrb != null) Fact("ESRB", m.Esrb, grid);
        if (g.SizeBytes > 0) Fact("Size", (g.SizeBytes / 1073741824.0).ToString("0.0") + " GB", grid);
        Fact("Installed in", g.Folder, grid);
        if (grid.Children.Count == 0) Fact("Details", g.AppId != null ? "Loading..." : "No details for this game yet.", grid);
        infoPanel.Children.Add(grid);
    }

    // description, developer and so on come from Steam's public store data (saved after the first time) and IGDB if set up
    async System.Threading.Tasks.Task LoadMeta()
    {
        Meta? m = null;
        try
        {
            if (g.AppId != null)
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "cache");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, "app_" + g.AppId + ".json");
                string json;
                if (File.Exists(file)) json = await File.ReadAllTextAsync(file);
                else
                {
                    using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus");
                    json = await http.GetStringAsync("https://store.steampowered.com/api/appdetails?appids=" + g.AppId + "&l=english");
                    await File.WriteAllTextAsync(file, json);
                }
                using var doc = JsonDocument.Parse(json);
                var d = doc.RootElement.GetProperty(g.AppId).GetProperty("data");
                string? J(string name) => d.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array
                    ? string.Join(", ", a.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.TryGetProperty("description", out var de) ? de.GetString() : null).Where(x => x != null)) : null;
                m = new Meta(
                    d.TryGetProperty("short_description", out var sd) ? System.Net.WebUtility.HtmlDecode(sd.GetString() ?? "") : null,
                    J("developers"), J("publishers"),
                    d.TryGetProperty("release_date", out var rd) && rd.TryGetProperty("date", out var dt) ? dt.GetString() : null,
                    J("genres"),
                    d.TryGetProperty("ratings", out var rt) && rt.TryGetProperty("esrb", out var es) && es.TryGetProperty("rating", out var er)
                        ? (er.GetString() ?? "").ToLowerInvariant() switch { "e" => "E", "e10" => "E10+", "t" => "T", "m" => "M", "ao" => "AO", "ec" => "EC", var o => o.ToUpperInvariant() } : null);
            }
        }
        catch (Exception e) { AppLog.Write("game row details failed: " + e.Message); }
        string? summary = null;
        try { var ig = await Igdb.GetAsync(g); summary = ig?.Summary; trailerUrl = ig?.Trailer; } catch { }
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            desc.Text = !string.IsNullOrWhiteSpace(m?.Desc) ? m!.Desc! : summary ?? "";
            genre.Text = m?.Genres?.Split(',')[0] ?? "";
            FillInfo(m ?? new Meta(null, null, null, null, null, null));
            ScheduleTrailer();
        });
    }

    static string? VideoId(string? url)
    {
        if (url == null) return null;
        var i = url.IndexOf("v=", StringComparison.Ordinal);
        if (i < 0) return null;
        var id = new string(url.Substring(i + 2).TakeWhile(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
        return id.Length == 11 ? id : null;
    }

    // after about 10 seconds on the page the trailer starts by itself
    void ScheduleTrailer()
    {
        return;   // trailers wait for the player: they start only when the Trailer button is pressed
        if (trailerUrl == null || trailerStarted || trailerOff || trailerTimer != null) return;
        trailerTimer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        trailerTimer.Tick += (_, _) => { trailerTimer?.Stop(); StartTrailer(); };
        trailerTimer.Start();
        AttachedToVisualTree += (_, _) => { GameLibrary.LaunchStatus += OnLaunchStatus; runTimer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; runTimer.Tick += async (_, _) => await PollRunning(); runTimer.Start(); _ = PollRunning(); };
        DetachedFromVisualTree += (_, _) => { GameLibrary.LaunchStatus -= OnLaunchStatus; runTimer?.Stop(); trailerTimer?.Stop(); trailer?.Stop(); };
    }

    void StopTrailer()
    {
        trailerTimer?.Stop(); trailerOff = true;
        if (trailer != null) { trailer.Stop(); Children.Remove(trailer); trailer = null; }
        trailerStarted = false;
    }

    // The trailer plays in the picture area on the right (a web video cannot sit behind the text on Windows). It keeps playing
    // while you move around and press buttons; it stops when you leave this page.
    void StartTrailer()
    {
        trailerTimer?.Stop();
        var id = VideoId(trailerUrl);
        if (id == null || trailerStarted) return;
        trailerStarted = true; trailerOff = false;
        // the same official player page the Guest Browse uses (it gives YouTube a proper web address to check, which avoids error 153)
        string dir;
        try { dir = YtPlayerPage.PlayerDir(); } catch (Exception ex) { AppLog.Write("trailer: " + ex.Message); trailerStarted = false; ShowNotice("The trailer could not start."); return; }
        var web = new WebViewHost("", "webview-yt-guest", "--autoplay-policy=no-user-gesture-required")
        {
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Scope = u => u.StartsWith("https://mhp.local/") || u.StartsWith("https://www.youtube-nocookie.com/") || u.StartsWith("https://www.youtube.com/") || u.StartsWith("about:") || u.Contains("google") || u.Contains("gstatic") || u.Contains("ytimg") || u.Contains("googlevideo"),
            Ready = w =>
            {
                w.SetVirtualHostNameToFolderMapping("mhp.local", dir, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
                w.Navigate("https://mhp.local/player.html?v=" + id);
            },
        };
        // keys pressed while the video has focus still work (Esc leaves the page)
        web.Accel = (vk, _) => { if (vk == 0x1B) Avalonia.Threading.Dispatcher.UIThread.Post(() => OnKey(Key.Escape)); };
        void Size()
        {
            double w = Math.Clamp(Bounds.Width - 64 - 780, 320, 1100);
            web.Width = w; web.Height = Math.Round(w * 9 / 16);
            web.Margin = new Thickness(0, 0, 64, 0);
        }
        Size(); SizeChanged += (_, _) => Size();
        trailer = web;
        web.Failed = m => Avalonia.Threading.Dispatcher.UIThread.Post(() => { StopTrailer(); ShowNotice("The trailer could not play. " + m); });
        Children.Add(web);
    }

    public bool AtTop => sel == 0;

    public void OnKey(Key key)
    {
        if (osk != null) { osk.OnKey(key); return; }
        if (fixOverlay.IsVisible)
        {
            if (key == Key.Escape) { TogglePanel(fixPanel, null); return; }
            if (key == Key.Down || key == Key.Right) sel = sel + 1 >= fixTo ? fixFrom : sel + 1;
            else if (key == Key.Up || key == Key.Left) sel = sel - 1 < fixFrom ? fixTo - 1 : sel - 1;
            else if (key == Key.Enter || key == Key.Space) { items[sel].act(); return; }
            FocusRing();
            return;
        }
        if (key == Key.Escape) { trailer?.Stop(); back(); return; }
        if (key == Key.Y || key == Key.F) { ToggleFav(); return; }
        int count = items.Count + (settingsPanel.IsVisible ? 1 : 0);   // the fit button comes last
        bool Hidden(int i) => i < items.Count && !items[i].box.IsEffectivelyVisible;
        if (key == Key.Down || key == Key.Right) { do sel = (sel + 1) % count; while (Hidden(sel)); }
        else if (key == Key.Up || key == Key.Left) { do sel = (sel - 1 + count) % count; while (Hidden(sel)); }
        else if (key == Key.Enter || key == Key.Space)
        {
            if (sel < items.Count) items[sel].act(); else CycleFit();
            return;
        }
        else return;
        FocusRing();
    }
}
