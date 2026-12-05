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
    readonly List<Border> cards = new();
    int sel;

    public StartChooser(AppSettings s, Action couch, Action pc, Action settings, HintBar hints, bool app = false)
    {
        this.couch = couch; this.pc = pc; this.settings = settings;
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
        var note = Ui.Text("Stuck? Hold Esc + F12 for 2 seconds, or Back + Start on the controller. Y opens Settings (Uninstall is in there, no code needed).", 16, false, "#9FB6CF");
        note.HorizontalAlignment = HorizontalAlignment.Center; note.TextWrapping = TextWrapping.Wrap; note.TextAlignment = TextAlignment.Center; note.MaxWidth = 900; note.Margin = new Thickness(0, 26, 0, 0);
        mid.Children.Add(note);
        Grid.SetRow(mid, 1); page.Children.Add(mid);
        Children.Add(page);
        hints.Set(("◀▶", "←→", "Move"), ("A", "Enter", "Select"), ("Y", "Y", "Settings"));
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
            bool on = i == sel;
            cards[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.Grad("#E61A3049", "#E6101D30");
            cards[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#6641617F");
            cards[i].BoxShadow = on ? BoxShadows.Parse("0 0 30 2 #409AFF66") : default;
        }
    }

    void Choose() { if (sel == 0) couch(); else pc(); }

    public void OnKey(Key key)
    {
        if (key == Key.Left && sel > 0) sel--;
        else if (key == Key.Right && sel < 1) sel++;
        else if (key == Key.Enter || key == Key.Space) { Choose(); return; }
        else if (key == Key.Y) { settings(); return; }
        else return;
        Paint();
    }
}
