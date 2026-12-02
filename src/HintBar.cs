using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Small strip at the bottom-right showing what the buttons do. Shows controller
// buttons when a pad is connected, keyboard keys otherwise.
public class HintBar : Border
{
    readonly StackPanel items = new() { Orientation = Orientation.Horizontal };
    readonly Func<bool> padConnected;
    readonly Func<string> padKind;
    (string pad, string key, string what)[] hints = Array.Empty<(string, string, string)>();
    bool lastPad;
    string lastKind = "Xbox";

    readonly Action<Avalonia.Input.Key>? press;

    readonly Func<string>? preset;
    string lastPreset = "";
    string? pressedRole;

    public HintBar(Func<bool> padConnected, Func<string> padKind, Action<Avalonia.Input.Key>? press = null, Func<string>? preset = null)
    {
        this.press = press;
        this.preset = preset;
        this.padConnected = padConnected;
        this.padKind = padKind;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        Margin = new Thickness(0, 0, 24, 14);
        Padding = new Thickness(16, 6);
        CornerRadius = new CornerRadius(18);
        Background = Ui.B("#AA0B0F1A");
        Child = items;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        t.Tick += (_, _) => { if (padConnected() != lastPad || padKind() != lastKind || (preset != null && preset() != lastPreset)) Render(); };
        t.Start();
    }

    // lights up the button picture for a moment when it is pressed (keyboard or controller)
    public void Flash(Avalonia.Input.Key k)
    {
        var role = k == Avalonia.Input.Key.Enter ? "A" : k == Avalonia.Input.Key.Escape ? "B" : k == Avalonia.Input.Key.Y ? "Y" : k == Avalonia.Input.Key.X ? "X" : k == Avalonia.Input.Key.S ? "≡" : k == Avalonia.Input.Key.PageUp ? "LB" : k == Avalonia.Input.Key.PageDown ? "RB" : null;
        if (role == null) return;
        pressedRole = role;
        Render();
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
        t.Tick += (_, _) => { t.Stop(); if (pressedRole == role) { pressedRole = null; Render(); } };
        t.Start();
    }

    public void Set(params (string pad, string key, string what)[] h) { hints = h; Render(); }

    // same button, named the way that controller names it
    string Glyph(string pad) => (lastKind, pad) switch
    {
        ("PlayStation", "A") => "✕",
        ("PlayStation", "B") => "○",
        ("PlayStation", "≡") => "Options",
        ("Switch", "≡") => "+",
        _ => pad,
    };

    // one look for every button in the bar: the pack's own pictures only when it has ALL of them, otherwise every button is drawn the same way
    void Render()
    {
        lastPad = padConnected();
        lastKind = padKind();
        lastPreset = preset?.Invoke() ?? "";
        items.Children.Clear();
        bool usePics = lastPreset != "" && hints.Length > 0 && hints.All(h => PadIcons.Role(lastPreset, h.pad, false, true) != null);
        foreach (var h in hints)
        {
            Control badgeOrPic;
            if (usePics)
            {
                var im = new Image { Source = PadIcons.Role(lastPreset, h.pad, pressedRole == h.pad, true) ?? PadIcons.Role(lastPreset, h.pad, false, true), Width = 46, Height = 46, VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapInterpolationMode(im, Avalonia.Media.Imaging.BitmapInterpolationMode.HighQuality);
                badgeOrPic = im;
            }
            else badgeOrPic = Drawn(h.pad, h.key, pressedRole == h.pad);
            var label = Ui.Text(h.what, 17, true, "#FFFFFFFF");
            label.Margin = new Thickness(8, 0, 0, 0);
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 0), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand) };
            item.Children.Add(badgeOrPic);
            item.Children.Add(label);
            if (h.pad == "A" || h.pad == "B" || h.pad == "Y" || h.pad == "X" || h.pad == "≡" || h.pad == "LB" || h.pad == "RB")
            {
                var key = h.pad == "A" ? Avalonia.Input.Key.Enter : h.pad == "B" ? Avalonia.Input.Key.Escape : h.pad == "Y" ? Avalonia.Input.Key.Y : h.pad == "X" ? Avalonia.Input.Key.X : h.pad == "LB" ? Avalonia.Input.Key.PageUp : h.pad == "RB" ? Avalonia.Input.Key.PageDown : Avalonia.Input.Key.S;
                item.PointerPressed += (_, _) => press?.Invoke(key);
            }
            items.Children.Add(item);
        }
    }

    // a drawn button: coloured glowing circles for a pad (Xbox colours, PlayStation symbols, Nintendo letters), key caps with no pad; goes dark while pressed
    Control Drawn(string role, string keyName, bool pressed)
    {
        string face, text, glow = "", glyph = Glyph(role);
        bool round = role is "A" or "B" or "X" or "Y";
        if (!lastPad)
        {
            glyph = keyName switch { "PageUp" => "PgUp", "PageDown" => "PgDn", "Escape" => "Esc", _ => keyName };
            face = "#2B3342"; text = "#FFFFFF"; round = false;
        }
        else if (lastKind == "PlayStation")
        {
            glyph = role switch { "A" => "✕", "B" => "○", "X" => "□", "Y" => "△", "LB" => "L1", "RB" => "R1", "≡" => "Options", _ => role };
            face = "#2B2F3A";
            text = role switch { "A" => "#6EA8FF", "B" => "#FF6B6B", "X" => "#FF8FCB", "Y" => "#5CE0A0", _ => "#FFFFFF" };
            if (round) glow = text;
        }
        else if (lastKind == "Switch")
        {
            glyph = role == "≡" ? "+" : role;
            face = round ? "#E8E8E8" : "#3A3F4B"; text = round ? "#111111" : "#FFFFFF";
        }
        else   // Xbox colours (also the default)
        {
            face = role switch { "A" => "#2FB457", "B" => "#D9453F", "X" => "#2F6FE0", "Y" => "#E6C229", _ => "#3A3F4B" };
            text = role == "Y" ? "#111111" : "#FFFFFF";
            if (round) glow = face;
        }
        if (pressed) { face = "#15181F"; glow = ""; }
        var b = new Border
        {
            Background = Ui.B(face), CornerRadius = new CornerRadius(round ? 15 : 8),
            MinWidth = round ? 30 : 34, Height = 30, Padding = new Thickness(round ? 0 : 8, 0),
            BorderBrush = Ui.B(round ? "#00000000" : "#66FFFFFF"), BorderThickness = new Thickness(round ? 0 : 1),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = glyph, FontSize = round ? 16 : 13, FontWeight = FontWeight.Bold, Foreground = Ui.B(text), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        if (glow != "") b.BoxShadow = BoxShadows.Parse("0 0 10 1 " + glow.Replace("#", "#88"));
        return b;
    }
}
