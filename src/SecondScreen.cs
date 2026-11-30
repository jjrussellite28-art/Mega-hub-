using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// A simple helper window for a second screen: big clock and the weather. Shows only if a second screen exists.
public class SecondScreenWindow : Window
{
    public static SecondScreenWindow? Current;

    public static string Toggle(Window main, bool on)
    {
        Current?.Close(); Current = null;
        if (!on) return "Second screen helper off.";
        var screens = main.Screens;
        var other = screens.All.FirstOrDefault(s => !s.IsPrimary) ?? screens.All.FirstOrDefault(s => s != screens.ScreenFromWindow(main));
        if (other == null) return "No second screen found.";
        var w = new SecondScreenWindow(other);
        Current = w; w.Show();
        return "Second screen helper on.";
    }

    SecondScreenWindow(Avalonia.Platform.Screen sc)
    {
        Title = "Mega Hub + (second screen)";
        SystemDecorations = SystemDecorations.None;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = sc.WorkingArea.Position;
        Width = sc.WorkingArea.Width / sc.Scaling; Height = sc.WorkingArea.Height / sc.Scaling;
        Background = Ui.B("#07111E");
        var clock = Ui.Clock(); clock.FontSize = 96; clock.HorizontalAlignment = HorizontalAlignment.Center;
        var name = Ui.Text("Mega Hub +", 28, true, "#69B8FF"); name.HorizontalAlignment = HorizontalAlignment.Center;
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 16 };
        sp.Children.Add(clock); sp.Children.Add(name);
        var g = new Grid(); g.Children.Add(GameRowStyle.Atmosphere(null)); g.Children.Add(sp);
        Content = g;
        KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); };
    }
}
