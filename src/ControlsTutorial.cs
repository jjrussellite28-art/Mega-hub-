using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// First-run practice screen (also in Settings › Controller): press each control and it turns green. Hold B for one second, or press Esc, to leave.
public class ControlsTutorial : Grid, IKeyHandler
{
    record Step(string Key, string Name, string What, Func<bool> Hit);
    readonly Action back;
    readonly List<Step> steps;
    readonly List<Border> cards = new();
    readonly HashSet<int> done = new();
    readonly TextBlock progress = Ui.Text("", 18, true, "#69B8FF");
    readonly TextBlock status = Ui.Text("", 16, false, "#CCFFFFFF");
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    DateTime? bSince;
    bool closed;

    static bool Down(ushort mask) => (Gamepad.LiveButtons & mask) != 0;

    public ControlsTutorial(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        steps = new()
        {
            new("D-pad", "Move", "D-pad or left stick: move around", () => Down(0x000F) || Math.Max(Math.Abs((int)Gamepad.LiveLX), Math.Abs((int)Gamepad.LiveLY)) > 16000),
            new("A", "Select", "Open or choose what is highlighted", () => Down(0x1000)),
            new("B", "Back", "Go back one step (hold it to leave this practice)", () => Down(0x2000)),
            new("X", "Apps", "Opens your apps", () => Down(0x4000)),
            new("Y", "Extra", "The extra action shown in the bottom bar", () => Down(0x8000)),
            new("LB", "Previous tab", "Tabs go left", () => Down(0x0100)),
            new("RB", "Next tab", "Tabs go right", () => Down(0x0200)),
            new("Menu ≡", "Menu", "Start button: the menu of the screen", () => Down(0x0010)),
            new("View ⧉", "Notifications", "The little two-window button", () => Down(0x0020)),
            new("Guide", "Mega Hub + bar", "Works over any game (press it again to close)", () => Down(0x0400)),
            new("Both sticks", "Pad mouse", "Click both sticks together: your pad becomes a mouse and keyboard for Windows. Do it again to switch it off.", () => Down(0x00C0)),
            new("RT / LT", "Click / options", "Pad mouse: right trigger clicks, left trigger opens the options bar", () => Gamepad.LiveRT > 100 || Gamepad.LiveLT > 100),
        };
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, null));
        var title = Ui.Text("Try your controls", 32, true); title.Margin = new Thickness(0, 22, 0, 2);
        var sub = Ui.Text("Press each button on your controller. It turns green when it works. No controller? Plug one in, or use the arrow keys, Enter and Esc.", 16, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 1100;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub); progress.Margin = new Thickness(0, 12, 0, 0); head.Children.Add(progress);
        Grid.SetRow(head, 1); page.Children.Add(head);

        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 0) };
        for (int i = 0; i < steps.Count; i++)
        {
            var st = steps[i];
            var tag = new Border { Padding = new Thickness(14, 6), CornerRadius = new CornerRadius(10), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), HorizontalAlignment = HorizontalAlignment.Left, Child = Ui.Text(st.Key, 18, true) };
            var name = Ui.Text(st.Name, 19, true);
            var what = Ui.Text(st.What, 13, false, "#BBFFFFFF"); what.TextWrapping = TextWrapping.Wrap;
            var col = new StackPanel { Spacing = 6 }; col.Children.Add(tag); col.Children.Add(name); col.Children.Add(what);
            var card = new Border { Width = 270, Height = 150, Margin = new Thickness(0, 0, 16, 16), Padding = new Thickness(16, 12), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2), Child = col };
            cards.Add(card); wrap.Children.Add(card);
        }
        Grid.SetRow(wrap, 2); page.Children.Add(wrap);
        status.Margin = new Thickness(4, 6, 0, 0);
        Grid.SetRow(status, 3); page.Children.Add(status);
        Children.Add(page);
        Paint();
        hints.Set(("B", "Esc", "Hold to leave"));
        timer.Tick += (_, _) => Poll();
        AttachedToVisualTree += (_, _) => { Gamepad.Intercept = _ => true; timer.Start(); };
        DetachedFromVisualTree += (_, _) => { timer.Stop(); if (Gamepad.Intercept != null) Gamepad.Intercept = null; };
    }

    void Poll()
    {
        if (closed) return;
        if (Gamepad.Intercept == null) Gamepad.Intercept = _ => true;   // the Guide bar gives it back when it closes
        for (int i = 0; i < steps.Count; i++)
            if (!done.Contains(i) && steps[i].Hit()) done.Add(i);
        if (PcTools.MouseOn && !done.Contains(10)) done.Add(10);
        // hold B for a second to leave (A when everything is green)
        if (Down(0x2000)) { bSince ??= DateTime.UtcNow; if (DateTime.UtcNow - bSince.Value > TimeSpan.FromSeconds(1)) { Leave(); return; } }
        else bSince = null;
        if (done.Count == steps.Count && Down(0x1000) && done.Contains(1)) { Leave(); return; }
        Paint();
    }

    void Leave() { if (closed) return; closed = true; timer.Stop(); if (Gamepad.Intercept != null) Gamepad.Intercept = null; back(); }

    void Paint()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool ok = done.Contains(i);
            cards[i].Background = ok ? Ui.Grad("#F01E7A44", "#F0135530") : Ui.B("#CC101C30");
            cards[i].BorderBrush = Ui.B(ok ? "#5BE08A" : "#33FFFFFF");
            cards[i].BoxShadow = ok ? BoxShadows.Parse("0 0 18 2 #305BE08A") : default;
        }
        progress.Text = done.Count + " of " + steps.Count + (done.Count == steps.Count ? "   All done! Press A to finish." : "");
        status.Text = Gamepad.IsConnected ? "Controller found." : "No controller found yet.";
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape) Leave();   // real keyboard: Esc (the pad's keys are held back while you practise)
    }
}
