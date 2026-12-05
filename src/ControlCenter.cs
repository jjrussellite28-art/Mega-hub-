using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using System.Runtime.InteropServices;

namespace MegaHubPlus;

public class CcActions
{
    public Action Close = () => { }, Resume = () => { }, QuitGame = () => { }, SwitchGame = () => { }, Home = () => { }, Media = () => { }, News = () => { }, Settings = () => { }, Discord = () => { }, BackToGame = () => { };
}

// The Home screen you get over a game or anywhere else: cards on top, a row of quick buttons underneath.
public class ControlCenter : Grid, IKeyHandler
{
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    static void Tap(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero); }

    record Item(string Name, Border Box, Action Act, Action<int>? Side = null);
    readonly List<Item> cards = new(), icons = new();
    readonly TextBlock caption = Ui.Text("", 17, true);
    readonly Action close;
    int row, col;

    public ControlCenter(AppSettings s, Game? running, CcActions a, HintBar hints)
    {
        close = a.Close;
        Background = Ui.B("#F2070D18");
        if (running != null)
        {
            var art = GameLibrary.ArtBrush(running.HeroPath ?? running.CoverPath);
            if (art != null) Children.Add(new Border { Background = art, Opacity = 0.28 });
        }
        RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto,60");
        var clock = Ui.Clock(); clock.FontSize = 26; clock.HorizontalAlignment = HorizontalAlignment.Right; clock.Margin = new Thickness(0, 28, 56, 0);
        Children.Add(clock);

        var cardRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, Margin = new Thickness(56, 0, 0, 24), HorizontalAlignment = HorizontalAlignment.Left };
        if (running != null)
        {
            Card(cardRow, "Playing now", running.Title, "#2E7BD6", "#1E3E7A", a.Resume, running.CoverPath);
            Card(cardRow, "Done for now", "Quit game", "#8A2430", "#4A1220", Sure(a.QuitGame));
            Card(cardRow, "Different game", "Quit and switch", "#2A6B4A", "#123A2A", Sure(a.SwitchGame));
        }
        else
        {
            Card(cardRow, "Your library", "Games", "#2E7BD6", "#1E3E7A", a.Home);
            Card(cardRow, "Watch and listen", "Media", "#6B3FA0", "#2E1850", a.Media);
            Card(cardRow, "Headlines", "News", "#2A6B4A", "#123A2A", a.News);
        }
        if (RemotePlay.MagpieRunning()) Card(cardRow, "Upscaling is on", "Stop upscaling", "#8A2430", "#4A1220", () => { RemotePlay.MagpieStop(); close(); });
        Card(cardRow, "Chat and voice", "Discord", "#5865F2", "#2E3590", a.Discord);
        Grid.SetRow(cardRow, 2); Children.Add(cardRow);

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 26, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
        Icon(bar, "", "Mega Hub + home", a.Home);
        if (running != null) Icon(bar, "", "Back to " + running.Title, a.Resume);
        Icon(bar, "", "Open Discord", a.Discord);
        if (running != null) Icon(bar, "", "Back to game after Discord", a.BackToGame);
        Icon(bar, "", "Music: play or pause", () => { if (MusicPlayer.Active) MusicPlayer.TogglePause(); caption.Text = MusicPlayer.Active ? "Music: play or pause" : "No music is playing"; });
        Icon(bar, "", "Volume (left and right), A mutes", () => Tap(0xAD), d => { Tap((byte)(d > 0 ? 0xAF : 0xAE)); });
        Icon(bar, "", "Mute Discord mic", () => { DiscordTools.ToggleMute(); caption.Text = "Sent your Mute shortcut (set it in Discord > Keybinds)"; });
        Icon(bar, "", "Deafen Discord", () => { DiscordTools.ToggleDeafen(); caption.Text = "Sent your Deafen shortcut (set it in Discord > Keybinds)"; });
        Icon(bar, "\uE962", "Mouse mode: sticks move the pointer (click both sticks to turn off)", () => { PcTools.ToggleMouse(); caption.Text = PcTools.MouseOn ? "Mouse mode ON. Click both sticks to turn it off." : "Mouse mode OFF. Controller mode is back."; });
        Icon(bar, "", "Profile and settings", a.Settings);
        Icon(bar, "", "Power (in Settings)", a.Settings);
        Grid.SetRow(bar, 3); Children.Add(bar);
        caption.HorizontalAlignment = HorizontalAlignment.Center; caption.Margin = new Thickness(0, 14, 0, 0);
        Grid.SetRow(caption, 4); Children.Add(caption);

        hints.Set(("A", "Enter", "Select"), ("B", "Esc", "Close"));
        Paint();
    }

    bool armed;
    // first press asks, second press does it
    Action Sure(Action go) => () =>
    {
        if (!armed) { armed = true; caption.Text = "This will quit your game. Do you want to continue? Press A again."; return; }
        armed = false; go();
    };

    void Card(Panel into, string small, string big, string c1, string c2, Action act, string? cover = null)
    {
        var art = cover != null ? GameLibrary.ArtBrush(cover) : null;
        var inner = new Grid { Width = 250, Height = 290 };
        if (art != null) inner.Children.Add(new Border { Background = art, Opacity = 0.9 });
        var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(18, 0, 18, 18), Spacing = 2 };
        txt.Children.Add(Ui.Text(small, 14, false, "#DDFFFFFF"));
        var b = Ui.Text(big, 22, true); b.TextWrapping = TextWrapping.Wrap; txt.Children.Add(b);
        inner.Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0.4, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#00000000"), 0), new GradientStop(Color.Parse("#CC000000"), 1) } } });
        inner.Children.Add(txt);
        var box = new Border { CornerRadius = new CornerRadius(20), ClipToBounds = true, BorderThickness = new Thickness(3), Background = Ui.Grad(c1, c2), Child = inner, Cursor = new Cursor(StandardCursorType.Hand) };
        var it = new Item(big, box, act);
        box.PointerPressed += (_, e) => { row = 0; col = cards.IndexOf(it); Paint(); act(); e.Handled = true; };
        cards.Add(it); into.Children.Add(box);
    }

    void Icon(Panel into, string glyph, string name, Action act, Action<int>? side = null)
    {
        var box = new Border { Width = 62, Height = 62, CornerRadius = new CornerRadius(31), BorderThickness = new Thickness(3), Background = Ui.B("#33FFFFFF"), Child = PlusParts.Glyph(glyph, 26), Cursor = new Cursor(StandardCursorType.Hand) };
        var it = new Item(name, box, act, side);
        box.PointerPressed += (_, e) => { row = 1; col = icons.IndexOf(it); Paint(); act(); e.Handled = true; };
        icons.Add(it); into.Children.Add(box);
    }

    public void Say(string m) => caption.Text = m;

    List<Item> Row => row == 0 ? cards : icons;

    void Paint()
    {
        armed = false;
        col = Math.Clamp(col, 0, Row.Count - 1);
        foreach (var c in cards) { var on = row == 0 && ReferenceEquals(c, cards[col]); c.Box.BorderBrush = Ui.B(on ? "#FFFFFF" : "#00FFFFFF"); c.Box.RenderTransform = on ? new ScaleTransform(1.05, 1.05) : null; }
        foreach (var c in icons) { var on = row == 1 && ReferenceEquals(c, icons[col]); c.Box.BorderBrush = Ui.B(on ? "#FFFFFF" : "#00FFFFFF"); c.Box.Background = Ui.B(on ? "#66FFFFFF" : "#33FFFFFF"); }
        caption.Text = Row[col].Name;
    }

    public void OnKey(Key key)
    {
        switch (key)
        {
            case Key.Escape: case Key.Back: close(); break;
            case Key.Left: if (col > 0) col--; else if (row == 1 && icons[col].Side != null) icons[col].Side!(-1); Paint(); break;
            case Key.Right: if (col < Row.Count - 1) col++; else if (row == 1 && icons[col].Side != null) icons[col].Side!(1); Paint(); break;
            case Key.Up: if (row == 1) { row = 0; col = Math.Min(col, cards.Count - 1); Paint(); } break;
            case Key.Down: if (row == 0) { row = 1; col = Math.Min(col, icons.Count - 1); Paint(); } break;
            case Key.Enter: case Key.Space: Row[col].Act(); break;
        }
    }
}
