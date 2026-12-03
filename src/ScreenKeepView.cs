using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;

namespace MegaHubPlus;

// "Keep these screens?" after a change: A keeps, B puts the old screens back. No answer = it goes back by itself after 15 seconds.
public class ScreenKeepView : Grid, IKeyHandler
{
    readonly Action keep, undo;
    readonly TextBlock count = Ui.Text("", 20, true, "#F5C542");
    readonly DispatcherTimer t = new() { Interval = TimeSpan.FromSeconds(1) };
    int left = 15;

    public ScreenKeepView(HintBar hints, Action keep, Action undo)
    {
        this.keep = keep; this.undo = undo;
        Background = Ui.B("#E6070E19");
        var col = new StackPanel { Spacing = 16, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 700 };
        col.Children.Add(Ui.Text("Keep these screens?", 38, true));
        var d = Ui.Text("If you can see this, the screens work. Press A to keep them. Press B (or do nothing) and they go back to how they were.", 18, false, "#CFE0F5"); d.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
        col.Children.Add(d); col.Children.Add(count);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, HorizontalAlignment = HorizontalAlignment.Center };
        var a = new Button { Content = "Keep  (A)", Padding = new Thickness(26, 12), FontSize = 20 }; a.Click += (_, _) => keep();
        var b = new Button { Content = "Go back  (B)", Padding = new Thickness(26, 12), FontSize = 20 }; b.Click += (_, _) => undo();
        row.Children.Add(a); row.Children.Add(b); col.Children.Add(row);
        Children.Add(col);
        hints.Set(("A", "Enter", "Keep"), ("B", "Esc", "Go back"));
        Show();
        t.Tick += (_, _) => { left--; Show(); if (left <= 0) t.Stop(); };
        t.Start();
        DetachedFromVisualTree += (_, _) => t.Stop();
    }

    void Show() => count.Text = "Going back in " + Math.Max(0, left) + " seconds";

    public void OnKey(Key key)
    {
        if (key == Key.Enter || key == Key.Space) keep();
        else if (key == Key.Escape || key == Key.Back) undo();
    }
}
