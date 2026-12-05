using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MegaHubPlus;

// VR: start SteamVR, the Meta Quest app or a wireless VR streamer from one screen. Mega Hub + only starts what you installed and opens each official page; nothing of theirs is included.
public class VrView : Grid, IKeyHandler
{
    record Vr(string Name, string Sub, string Letter, string C1, string C2, string Url, Func<string?> Find, bool Steam = false);
    const double TileW = 230, TileH = 230;
    readonly Action back;
    readonly Action<string> launch;
    readonly List<Vr> items;
    readonly List<Border> tiles = new();
    readonly List<string?> found = new();
    readonly List<TextBlock> status = new();
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    int sel;

    static string? SteamVr()
    {
        try
        {
            var sp = GameLibrary.SteamPath(); if (string.IsNullOrEmpty(sp)) return null;
            return Directory.Exists(Path.Combine(sp, "steamapps", "common", "SteamVR")) ? "steam://run/250820" : null;
        }
        catch { return null; }
    }
    static string? SteamApp(string folder, string id)
    {
        try { var sp = GameLibrary.SteamPath(); return !string.IsNullOrEmpty(sp) && Directory.Exists(Path.Combine(sp, "steamapps", "common", folder)) ? "steam://run/" + id : null; }
        catch { return null; }
    }
    static string? Exe(params string[] paths) => paths.FirstOrDefault(File.Exists);
    static string? ByName(string name) { var f = AppShelf.Find(new ShelfEntry { Id = "custom-vr", Name = name }); return f != null && f.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? f.Path : null; }

    public VrView(AppSettings s, Action back, Action<string> launch, HintBar hints)
    {
        this.back = back; this.launch = launch;
        VrOverlay.Say = m => Dispatcher.UIThread.Post(() => notice.Text = m);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        items = new()
        {
            new("Mega Hub + in VR", "Show this app inside your headset. A shows or hides it. Y/X: closer or farther, LB/RB: smaller or bigger, Start: flat or curved. Starts SteamVR for you.", "H", "#27D6B8", "#0B4F55", "", () => "overlay"),
            new("SteamVR", "Play VR games from Steam", "S", "#2E7BD6", "#16305E", "https://store.steampowered.com/app/250820/SteamVR/", SteamVr, true),
            new("Desktop+", "Your PC screen in VR: move, resize, curve it, use the laser as a mouse", "D", "#4C8DFF", "#1B2F7A", "https://store.steampowered.com/app/1494460/Desktop/", () => SteamApp("DesktopPlus", "1494460"), true),
            new("Bigscreen", "A free virtual movie theater to watch on a huge screen", "B", "#E0508A", "#5A1030", "https://store.steampowered.com/app/457550/Bigscreen_Beta/", () => SteamApp("Bigscreen", "457550"), true),
            new("Meta Quest Link", "Quest headset with a cable or Air Link", "M", "#6A5BE0", "#2A1F6B", "https://www.meta.com/help/quest/articles/headsets-and-accessories/oculus-link/set-up-link/", () => Exe(Path.Combine(pf, "Oculus", "Support", "oculus-client", "OculusClient.exe"))),
            new("Virtual Desktop", "Wireless VR for Quest (its PC streamer)", "V", "#27D6B8", "#0B4F55", "https://www.vrdesktop.net/", () => ByName("Virtual Desktop Streamer")),
            new("ALVR", "Free wireless VR streaming (community-made)", "A", "#FF9A3C", "#7A2F0B", "https://github.com/alvr-org/ALVR/releases", () => ByName("ALVR")),
        };
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, back));
        var title = Ui.Text("VR", 30, true); title.Margin = new Thickness(0, 22, 0, 2);
        var sub = Ui.Text("Start your VR software from here. A opens one that is installed; if it is not, A opens its official page. Put the headset on after it says it is ready.", 15, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 1000;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 24, 0, 0) };
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i; var it = items[i];
            var plate = new Border { Width = 104, Height = 104, CornerRadius = new CornerRadius(24), Background = Ui.Grad(it.C1, it.C2), HorizontalAlignment = HorizontalAlignment.Center, Child = Ui.Text(it.Letter, 52, true) };
            ((TextBlock)plate.Child).HorizontalAlignment = HorizontalAlignment.Center; ((TextBlock)plate.Child).VerticalAlignment = VerticalAlignment.Center;
            var name = Ui.Text(it.Name, 20, true); name.HorizontalAlignment = HorizontalAlignment.Center;
            var what = Ui.Text(it.Sub, 13, false, "#BBFFFFFF"); what.HorizontalAlignment = HorizontalAlignment.Center; what.TextAlignment = TextAlignment.Center; what.TextWrapping = TextWrapping.Wrap; what.MaxWidth = TileW - 24;
            var st = Ui.Text("Checking...", 13, true, "#BBFFFFFF"); st.HorizontalAlignment = HorizontalAlignment.Center;
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 8 };
            col.Children.Add(plate); col.Children.Add(name); col.Children.Add(what); col.Children.Add(st);
            var tile = new Border { Width = TileW, Height = TileH, Margin = new Thickness(0, 0, 16, 16), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
            tile.PointerEntered += (_, _) => { sel = idx; Paint(); };
            tile.PointerPressed += (_, e) => { sel = idx; Paint(); Activate(); e.Handled = true; };
            tiles.Add(tile); found.Add(null); status.Add(st); wrap.Children.Add(tile);
        }
        Grid.SetRow(wrap, 2); page.Children.Add(wrap);
        notice.TextWrapping = TextWrapping.Wrap; notice.Margin = new Thickness(4, 8, 0, 0);
        Grid.SetRow(notice, 3); page.Children.Add(notice);
        Children.Add(page);
        Paint();
        hints.Set(("A", "Enter", "Open"), ("B", "Esc", "Back"));
        _ = Task.Run(() =>
        {
            for (int i = 0; i < items.Count; i++)
            {
                int idx = i; string? p = null; try { p = items[i].Find(); } catch { }
                Dispatcher.UIThread.Post(() => { found[idx] = p; status[idx].Text = p != null ? "Installed" : "Get it"; status[idx].Foreground = Ui.B(p != null ? "#8FE3A6" : "#FFD0A0"); });
            }
        });
    }

    IntPtr OverlayWindow()
    {
        var w = this.GetVisualRoot() as Avalonia.Controls.Window;
        return w?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
    }

    void Paint()
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            bool on = i == sel;
            tiles[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            tiles[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            tiles[i].BoxShadow = on ? BoxShadows.Parse("0 0 22 3 #409AFF88") : default;
        }
    }

    void Activate()
    {
        var it = items[sel]; var p = found[sel] ?? it.Find();
        try
        {
            if (p == "overlay")
            {
                if (VrOverlay.On) { VrOverlay.Stop(); notice.Text = "Mega Hub + removed from the headset."; }
                else notice.Text = VrOverlay.Start(OverlayWindow());
                return;
            }
            if (p != null)
            {
                if (p.StartsWith("steam:")) Process.Start(new ProcessStartInfo(p) { UseShellExecute = true });
                else launch(p);
                notice.Text = "Starting " + it.Name + "... put the headset on when it says it is ready.";
                return;
            }
            Process.Start(new ProcessStartInfo(it.Url) { UseShellExecute = true });
            notice.Text = "Opened the official " + it.Name + " page in your browser. Install it there, then come back and press A.";
        }
        catch { notice.Text = "Could not start it."; }
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Enter || key == Key.Space) { Activate(); return; }
        if (VrOverlay.On)
        {
            bool did = true;
            if (key == Key.Y) VrOverlay.Distance += 0.2f; else if (key == Key.X) VrOverlay.Distance -= 0.2f;
            else if (key == Key.PageDown) VrOverlay.Width -= 0.3f; else if (key == Key.PageUp) VrOverlay.Width += 0.3f;
            else if (key == Key.S) VrOverlay.Curve = VrOverlay.Curve > 0.05f ? 0f : 0.25f;
            else did = false;
            if (did) { VrOverlay.Apply(); notice.Text = "Distance " + VrOverlay.Distance.ToString("0.0") + " m, width " + VrOverlay.Width.ToString("0.0") + " m"; return; }
        }
        if (key == Key.Right && sel < tiles.Count - 1) sel++;
        else if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Down) sel = Math.Min(tiles.Count - 1, sel + 3);
        else if (key == Key.Up) sel = Math.Max(0, sel - 3);
        else return;
        notice.Text = ""; Paint();
    }
}
