using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// The Options side panel (the Menu / Start button on the Home screens): quick switches on the right, the screen you were on stays dimmed behind it.
public class OptionsPanel : Grid, IKeyHandler
{
    readonly AppSettings s;
    readonly Action close, settings, wifi;
    readonly StackPanel list = new() { Spacing = 8 };
    readonly TextBlock desc = Ui.Text("", 15, false, "#CFE0F5");
    readonly List<(string title, Func<string> note, string help, Action act, Border box)> rows = new();
    int sel;

    public OptionsPanel(AppSettings s, HintBar hints, Action close, Action settings, Action wifi)
    {
        this.s = s; this.close = close; this.settings = settings; this.wifi = wifi;
        Background = Ui.B("#99000000");
        PointerPressed += (_, e) => { if (e.Source == this) close(); };
        var panel = new Border { Width = 470, HorizontalAlignment = HorizontalAlignment.Right, Background = Ui.B("#F2121A28"), BorderBrush = Ui.B("#33FFFFFF"), BorderThickness = new Thickness(1, 0, 0, 0), Padding = new Thickness(26, 30) };
        var col = new StackPanel { Spacing = 14 };
        col.Children.Add(Ui.Text("Options", 30, true));
        desc.TextWrapping = TextWrapping.Wrap; desc.MinHeight = 90;
        Add("Settings", () => "All settings", "Opens the full Settings.", settings);
        Add("Focus", () => s.KeepFocus ? "LOCKED" : "FREE", "LOCKED: Mega Hub + takes the controller back if focus falls to the desktop, so you never need a mouse click. FREE: it stays wherever you click. Press A to switch.", () => { s.KeepFocus = !s.KeepFocus; s.Save(); });
        Add("Mouse", () => PcTools.MouseOn ? "ON" : "OFF", "The pad moves a mouse pointer. Press A to switch.", () => PcTools.ToggleMouse());
        Add("Wi-Fi", () => "Choose a network", "Opens the Wi-Fi screen.", wifi);
        col.Children.Add(list);
        col.Children.Add(desc);
        panel.Child = col;
        Children.Add(panel);
        hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Close"), ("▲▼", "↑↓", "Move"));
        Paint();
    }

    void Add(string title, Func<string> note, string help, Action act)
    {
        var name = Ui.Text(title, 20, true); var n = Ui.Text(note(), 14, false, "#AAFFFFFF");
        var sp = new StackPanel(); sp.Children.Add(name); sp.Children.Add(n);
        var box = new Border { Padding = new Thickness(16, 12), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = sp, Cursor = new Cursor(StandardCursorType.Hand) };
        int idx = rows.Count;
        box.PointerPressed += (_, e) => { sel = idx; Run(); e.Handled = true; };
        rows.Add((title, note, help, act, box)); list.Children.Add(box);
    }

    void Run() { rows[sel].act(); Refresh(); }

    void Refresh()
    {
        for (int i = 0; i < rows.Count; i++) ((TextBlock)((StackPanel)rows[i].box.Child!).Children[1]).Text = rows[i].note();
        Paint();
    }

    void Paint()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == sel;
            rows[i].box.Background = Ui.B(on ? "#F0265888" : "#99101C30");
            rows[i].box.BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
        }
        desc.Text = rows[sel].help;
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back || key == Key.S) { close(); return; }
        if (key == Key.Enter || key == Key.Space) { Run(); return; }
        if (key == Key.Down) sel = Math.Min(rows.Count - 1, sel + 1);
        else if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else return;
        Paint();
    }
}
