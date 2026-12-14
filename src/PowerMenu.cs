using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using System.Diagnostics;

namespace MegaHubPlus;

// The Power button in the top bar: Sleep, Restart, Shut down, Lock. Restart and Shut down ask to press again so nothing happens by accident.
public class PowerMenu : Grid, IKeyHandler
{
    readonly Action close;
    readonly List<(string name, string glyph, Action run, bool confirm)> items = new();
    readonly List<Border> rows = new();
    readonly TextBlock hint;
    int sel;
    int armed = -1;   // the row that is waiting for its second press

    public PowerMenu(Action close)
    {
        this.close = close;
        Background = Ui.B("#C8000000");
        items.Add(("Sleep", "", () => Run("rundll32.exe", "powrprof.dll,SetSuspendState 0,1,0"), false));
        items.Add(("Restart", "", () => Run("shutdown.exe", "/r /t 0"), true));
        items.Add(("Shut down", "", () => Run("shutdown.exe", "/s /t 0"), true));
        items.Add(("Lock", "", () => Run("rundll32.exe", "user32.dll,LockWorkStation"), false));
        var card = new Border
        {
            Background = Ui.B("#10223F"), BorderBrush = Ui.B("#3D6FB8"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(20),
            Padding = new Thickness(30, 26), Width = 420, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            BoxShadow = BoxShadows.Parse("0 0 40 6 #553D6FB8"),
        };
        var col = new StackPanel { Spacing = 10 };
        col.Children.Add(Ui.Text("Power", 30, true));
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            line.Children.Add(new TextBlock { Text = items[i].glyph, FontFamily = new FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"), FontSize = 24, Foreground = Brushes.White, Width = 32, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(Ui.Text(items[i].name, 24, true));
            var b = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(3), Padding = new Thickness(18, 12), Cursor = new Cursor(StandardCursorType.Hand), Child = line };
            b.PointerEntered += (_, _) => { sel = idx; armed = -1; Paint(); };
            b.PointerPressed += (_, e) => { sel = idx; Activate(); e.Handled = true; };
            rows.Add(b); col.Children.Add(b);
        }
        hint = Ui.Text("A  Select      B  Close", 15, false, "#7F97BC"); hint.Margin = new Thickness(0, 8, 0, 0);
        col.Children.Add(hint);
        card.Child = col;
        Children.Add(card);
        Paint();
    }

    static void Run(string exe, string args)
    {
        try { Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true }); } catch { }
    }

    void Paint()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == sel;
            rows[i].Background = Ui.B(on ? "#34508A" : "#1A2E52");
            rows[i].BorderBrush = on ? Brushes.White : Brushes.Transparent;
        }
        hint.Text = armed == sel ? "Anything not saved will be lost. Press A again to " + items[sel].name.ToLower() + ", or B to cancel." : "A  Select      B  Close";
    }

    void Activate()
    {
        if (items[sel].confirm && armed != sel) { armed = sel; Paint(); return; }
        close();
        items[sel].run();
    }

    public void OnKey(Key key)
    {
        if (key == Key.Up) { sel = (sel + items.Count - 1) % items.Count; armed = -1; }
        else if (key == Key.Down) { sel = (sel + 1) % items.Count; armed = -1; }
        else if (key == Key.Enter || key == Key.Space) { Activate(); return; }
        else if (key == Key.Escape || key == Key.Back) { if (armed >= 0) armed = -1; else { close(); return; } }
        else return;
        Paint();
    }
}
