using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Shown right after you sign in to Windows when Mega Hub + is your shell: Couch mode or PC mode.
public class StartChooser : Grid, IKeyHandler
{
    readonly Action couch, pc, settings;
    readonly AppSettings st;
    readonly List<Border> cards = new();
    int sel;
    Border? ctlRow, ctlTrack, ctlKnob;
    TextBlock? ctlState;
    bool onCtl;

    public StartChooser(AppSettings s, Action couch, Action pc, Action settings, HintBar hints, bool app = false)
    {
        this.couch = couch; this.pc = pc; this.settings = settings; st = s;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 22;
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        brand.Children.Add(GameRowStyle.Mark()); brand.Children.Add(Ui.Text("Mega Hub +", 22, true));
        top.Children.Add(brand); Grid.SetColumn(clock, 1); top.Children.Add(clock);
        page.Children.Add(top);

        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 14 };
        var h = Ui.Text("How do you want to use this PC?", 44, true); h.HorizontalAlignment = HorizontalAlignment.Center;
        var sub = Ui.Text("Pick one. You can change it any time in Settings.", 18, false, "#A9C0D8"); sub.HorizontalAlignment = HorizontalAlignment.Center;
        mid.Children.Add(h); mid.Children.Add(sub);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 36, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 30, 0, 0) };
        row.Children.Add(Card(0, "🎮", "Couch mode", app ? "Full screen on your TV, controller first." : "Mega Hub + takes the whole screen. The Windows key and the desktop are locked out."));
        row.Children.Add(Card(1, "🖥", "PC mode", app ? "A normal window on your PC screen." : "Normal Windows desktop. Mega Hub + closes completely and uses no memory."));
        mid.Children.Add(row);
        if (!app) mid.Children.Add(ControlRow());
        var note = Ui.Text("Stuck? Hold Esc + F12 for 2 seconds, or Back + Start on the controller. Y opens Settings (Uninstall is in there, no code needed).", 16, false, "#9FB6CF");
        note.HorizontalAlignment = HorizontalAlignment.Center; note.TextWrapping = TextWrapping.Wrap; note.TextAlignment = TextAlignment.Center; note.MaxWidth = 900; note.Margin = new Thickness(0, 26, 0, 0);
        mid.Children.Add(note);
        Grid.SetRow(mid, 1); page.Children.Add(mid);
        Children.Add(page);
        hints.Set(("◀▶", "←→", "Move"), ("▲▼", "↓", "Controller switch"), ("A", "Enter", "Select"), ("Y", "Y", "Settings"));
        Paint();
    }

    Border Card(int idx, string icon, string name, string text)
    {
        var col = new StackPanel { Spacing = 14 };
        col.Children.Add(new Border { Width = 76, Height = 76, CornerRadius = new CornerRadius(18), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = icon, FontSize = 36, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        col.Children.Add(Ui.Text(name, 34, true));
        var t = Ui.Text(text, 18, false, "#C3D6EA"); t.TextWrapping = TextWrapping.Wrap; col.Children.Add(t);
        var c = new Border { Width = 480, Height = 300, Padding = new Thickness(34), CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), Child = col, Cursor = new Cursor(StandardCursorType.Hand) };
        c.PointerEntered += (_, _) => { sel = idx; Paint(); };
        c.PointerPressed += (_, e) => { sel = idx; Paint(); Choose(); e.Handled = true; };
        cards.Add(c);
        return c;
    }

    void Paint()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == sel && !onCtl;
            cards[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.Grad("#E61A3049", "#E6101D30");
            cards[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#6641617F");
            cards[i].BoxShadow = on ? BoxShadows.Parse("0 0 30 2 #409AFF66") : default;
        }
        if (ctlRow == null) return;
        ctlRow.Background = onCtl ? Ui.Grad("#F0265888", "#F0193956") : Ui.Grad("#E61A3049", "#E6101D30");
        ctlRow.BorderBrush = Ui.B(onCtl ? "#79BDFF" : "#6641617F");
        ctlRow.BoxShadow = onCtl ? BoxShadows.Parse("0 0 30 2 #409AFF66") : default;
        bool ctlOn = st.PcController;
        ctlTrack!.Background = Ui.B(ctlOn ? "#2E8F57" : "#2A3646");
        ctlKnob!.HorizontalAlignment = ctlOn ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        ctlState!.Text = ctlOn ? "On" : "Off";
        ctlState.Foreground = Ui.B(ctlOn ? "#7FD69B" : "#8FA3BD");
    }

    // the Controller switch under the two cards. Off by default; only matters when you choose PC mode.
    Border ControlRow()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto") };
        var icon = new TextBlock { Text = "🎮", FontSize = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        texts.Children.Add(Ui.Text("Controller in PC mode", 22, true));
        var d = Ui.Text("Your pad works as a mouse and keyboard on the Windows desktop. Mega Hub + stays hidden in the background only while this is on. Click both sticks to turn it off.", 15, false, "#A9C0D8");
        d.TextWrapping = TextWrapping.Wrap; texts.Children.Add(d);
        ctlKnob = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Ui.B("#FFFFFF"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3) };
        ctlTrack = new Border { Width = 56, Height = 28, CornerRadius = new CornerRadius(14), Child = ctlKnob, VerticalAlignment = VerticalAlignment.Center };
        ctlState = Ui.Text("Off", 18, true); ctlState.Margin = new Thickness(14, 0, 0, 0); ctlState.VerticalAlignment = VerticalAlignment.Center; ctlState.MinWidth = 34;
        Grid.SetColumn(texts, 1); Grid.SetColumn(ctlTrack, 2); Grid.SetColumn(ctlState, 3);
        grid.Children.Add(icon); grid.Children.Add(texts); grid.Children.Add(ctlTrack); grid.Children.Add(ctlState);
        ctlRow = new Border { Width = 996, Padding = new Thickness(26, 16), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2), Child = grid, Cursor = new Cursor(StandardCursorType.Hand), Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
        ctlRow.PointerEntered += (_, _) => { onCtl = true; Paint(); };
        ctlRow.PointerPressed += (_, e) => { onCtl = true; FlipCtl(); e.Handled = true; };
        return ctlRow;
    }

    void FlipCtl() { st.PcController = !st.PcController; st.Save(); Paint(); }

    void Choose() { if (sel == 0) couch(); else pc(); }

    public void OnKey(Key key)
    {
        if (key == Key.Y) { settings(); return; }
        if (key == Key.Down && ctlRow != null && !onCtl) onCtl = true;
        else if (key == Key.Up && onCtl) onCtl = false;
        else if (key == Key.Left && !onCtl && sel > 0) sel--;
        else if (key == Key.Right && !onCtl && sel < 1) sel++;
        else if (key == Key.Enter || key == Key.Space) { if (onCtl) FlipCtl(); else Choose(); return; }
        else return;
        Paint();
    }
}
