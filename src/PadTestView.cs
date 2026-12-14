using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Shows every button of the controller and lights it up while it is pressed.
public class PadTestView : Grid, IKeyHandler
{
    record Tile(string Role, string Label, ushort Mask, Border Box, Image Pic, Avalonia.Media.Imaging.Bitmap? Up, Avalonia.Media.Imaging.Bitmap? Down, Border? Bar);

    readonly Action back;
    readonly Func<string> preset;
    readonly List<Tile> tiles = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    Border? lDot, rDot;

    public PadTestView(Action back, Func<string> preset)
    {
        this.back = back; this.preset = preset;
        Background = Ui.Grad("#0A1220", "#0E1A33");
        var col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(30) };
        col.Children.Add(Ui.Text("Button test", 32, true));
        var sub = Ui.Text(PadIcons.Pretty(preset()) + ". Press any button on your controller or keyboard; it lights up. Leave with Esc on the keyboard, or hold Back on the controller for 2 seconds.", 16, false, "#CCFFFFFF");
        sub.Margin = new Thickness(0, 4, 0, 18); sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 900; sub.TextAlignment = TextAlignment.Center;
        col.Children.Add(sub);

        // laid out like a real controller: shoulders on top, D-pad left, face buttons right, Back / Start and the sticks in the middle
        Border Put(string role, string label, ushort mask, bool trigger = false) { var t = Make(role, label, mask, trigger); tiles.Add(t); return t.Box; }
        StackPanel Row(params Border[] b) { var r = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var x in b) r.Children.Add(x); return r; }
        Grid Cross(Border up, Border left, Border right, Border down)
        {
            var g = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
            for (int i = 0; i < 3; i++) { g.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto)); }
            void At(Border b, int r, int c) { Grid.SetRow(b, r); Grid.SetColumn(b, c); g.Children.Add(b); }
            At(up, 0, 1); At(left, 1, 0); At(right, 1, 2); At(down, 2, 1);
            return g;
        }
        var leftSide = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        leftSide.Children.Add(Row(Put("LT", "LT", 0, true), Put("LB", "LB", 0x0100)));
        leftSide.Children.Add(Cross(Put("UP", "Up", 0x0001), Put("LEFT", "Left", 0x0004), Put("RIGHT", "Right", 0x0008), Put("DOWN", "Down", 0x0002)));
        var rightSide = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        rightSide.Children.Add(Row(Put("RB", "RB", 0x0200), Put("RT", "RT", 0, true)));
        rightSide.Children.Add(Cross(Put("Y", "Y", 0x8000), Put("X", "X", 0x4000), Put("B", "B", 0x2000), Put("A", "A", 0x1000)));
        var middle = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(26, 0) };
        middle.Children.Add(Row(Put("BACK", "Back", 0x0020), Put("≡", "Start", 0x0010)));
        middle.Children.Add(Row(Put("LS", "Left stick", 0x0040), Put("RS", "Right stick", 0x0080)));
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(middle, 1); Grid.SetColumn(rightSide, 2);
        layout.Children.Add(leftSide); layout.Children.Add(middle); layout.Children.Add(rightSide);
        col.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 640, Child = layout });
        Children.Add(col);
        timer.Tick += (_, _) => Tick();
        AttachedToVisualTree += (_, _) => timer.Start();
        DetachedFromVisualTree += (_, _) => timer.Stop();
    }

    Tile Make(string role, string label, ushort mask, bool trigger)
    {
        var p = preset();
        var up = PadIcons.Role(p, role, false);
        var down = PadIcons.Role(p, role, true) ?? up;
        var img = new Image { Width = 60, Height = 60, Source = up, HorizontalAlignment = HorizontalAlignment.Center };
        RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
        var st = new StackPanel();
        if (up != null) st.Children.Add(img);
        else
        {
            var badge = new Border { Width = 60, Height = 60, CornerRadius = new CornerRadius(30), Background = Ui.B("#334466"), Child = Ui.Text(label.Length <= 3 ? label : label.Substring(0, 2), 18, true) };
            ((TextBlock)badge.Child!).HorizontalAlignment = HorizontalAlignment.Center;
            st.Children.Add(badge);
        }
        var name = Ui.Text(label, 14, true, "#DDFFFFFF");
        name.HorizontalAlignment = HorizontalAlignment.Center; name.Margin = new Thickness(0, 6, 0, 0);
        st.Children.Add(name);
        Border? bar = null;
        if (trigger)
        {
            bar = new Border { Height = 6, Width = 0, HorizontalAlignment = HorizontalAlignment.Left, Background = Ui.B("#46D2FF"), CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 6, 0, 0) };
            st.Children.Add(bar);
        }
        var box = new Border { Width = 110, Margin = new Thickness(6), Padding = new Thickness(10), CornerRadius = new CornerRadius(14), Background = Ui.B("#101A2D"), BorderBrush = Ui.B("#2B3A52"), BorderThickness = new Thickness(2), Child = st };
        return new Tile(role, label, mask, box, img, up, down, bar);
    }

    DateTime? backSince;

    void Tick()
    {
        if ((Gamepad.LiveButtons & 0x0020) != 0 && (Gamepad.LiveButtons & 0x0010) == 0)
        {
            backSince ??= DateTime.UtcNow;
            if (DateTime.UtcNow - backSince.Value > TimeSpan.FromSeconds(2)) { timer.Stop(); back(); return; }
        }
        else backSince = null;
        bool Key(string r) => r switch
        {
            "A" => keys.Contains(Avalonia.Input.Key.Enter),
            "B" => keys.Contains(Avalonia.Input.Key.Escape),
            "Y" => keys.Contains(Avalonia.Input.Key.Y),
            "UP" => keys.Contains(Avalonia.Input.Key.Up), "DOWN" => keys.Contains(Avalonia.Input.Key.Down),
            "LEFT" => keys.Contains(Avalonia.Input.Key.Left), "RIGHT" => keys.Contains(Avalonia.Input.Key.Right),
            "≡" => keys.Contains(Avalonia.Input.Key.S),
            "LB" => keys.Contains(Avalonia.Input.Key.PageUp), "RB" => keys.Contains(Avalonia.Input.Key.PageDown),
            _ => false,
        };
        foreach (var t in tiles)
        {
            bool on = t.Mask != 0 ? (Gamepad.LiveButtons & t.Mask) != 0 : false;
            if (t.Role == "LT" && Gamepad.LiveLT > 40) on = true;
            if (t.Role == "RT" && Gamepad.LiveRT > 40) on = true;
            if (Key(t.Role)) on = true;
            if (t.Bar != null) t.Bar.Width = 90.0 * (t.Role == "LT" ? Gamepad.LiveLT : Gamepad.LiveRT) / 255;
            t.Box.Background = Ui.B(on ? "#13203A" : "#101A2D");
            t.Box.BorderBrush = Ui.B(on ? "#79BDFF" : "#2B3A52");
            t.Box.BoxShadow = on ? BoxShadows.Parse("0 0 22 2 #6679BDFF") : default;
            if (t.Pic.Source != null) t.Pic.Source = on ? t.Down : t.Up;
        }
        keys.Clear();
    }

    readonly HashSet<Key> keys = new();

    public void OnKey(Key key)
    {
        // Escape from the keyboard leaves; Escape made by the pad's B button just lights B up
        if (key == Key.Escape && (Gamepad.LiveButtons & 0x2000) == 0) { back(); return; }
        keys.Add(key);
    }
}
