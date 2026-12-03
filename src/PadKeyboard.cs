using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// A small keyboard and mouse helper that floats over any program (Windows prompts, browsers, launchers).
// It never takes the focus: what you press goes into the program that is in front. Use it with the pad mouse (right trigger = click).
public class PadKeyboard : Window
{
    static PadKeyboard? cur;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

    public static void Toggle()
    {
        if (!OperatingSystem.IsWindows()) return;
        if (cur != null) { cur.Close(); cur = null; return; }
        cur = new PadKeyboard(); cur.Show();
    }

    // the look, chosen in Settings › Controller › Pad keyboard look
    public static readonly (string name, string hex)[] KeyColours = { ("Deep navy", "#1B2A47"), ("Black", "#14161C"), ("Slate", "#2B3342"), ("Purple", "#2E2250"), ("Forest", "#17372A"), ("Crimson", "#4A1B25") };
    public static readonly (string name, string hex)[] Glows = { ("Off", ""), ("Blue", "#69B8FF"), ("Green", "#3DDC84"), ("Red", "#FF4D5E"), ("Purple", "#B07CFF"), ("Amber", "#FFC24A"), ("White", "#FFFFFF") };
    public static readonly (string name, string font)[] Fonts = { ("Segoe UI (default)", "Segoe UI"), ("Bahnschrift (sporty)", "Bahnschrift"), ("Consolas (code)", "Consolas"), ("Segoe UI Black (bold)", "Segoe UI Black"), ("Comic Sans (fun)", "Comic Sans MS") };
    public static readonly string[] LabelStyles = { "Small letters (q w e)", "Capital letters (Q W E)" };
    public static readonly (string name, double k)[] Sizes = { ("Small", 0.85), ("Normal", 1.0), ("Big", 1.2) };
    static AppSettings L = new();
    bool shift, ctrl;
    readonly List<(Border b, string lower, string upper)> letters = new();
    Border? shiftKey, ctrlKey;

    PadKeyboard()
    {
        L = AppSettings.Load();
        Title = "Mega Hub + keyboard";
        SystemDecorations = SystemDecorations.None;
        Topmost = true; ShowActivated = false; ShowInTaskbar = false; CanResize = false;
        Background = Ui.B("#F00C1830");
        Width = 920 * Sizes[Math.Clamp(L.KbSize, 0, Sizes.Length - 1)].k;
        WindowStartupLocation = WindowStartupLocation.Manual;
        var col = new StackPanel { Spacing = 4, Margin = new Thickness(16, 12) };
        var head = new Grid();
        head.Children.Add(Ui.Text("Mega Hub +  ·  pad keyboard", 18, true, "#69B8FF"));
        var hint = Ui.Text("move the pad mouse, right trigger = tap · X closes", 13, false, "#99FFFFFF"); hint.HorizontalAlignment = HorizontalAlignment.Right; hint.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(hint); col.Children.Add(head);
        col.Children.Add(Row(Q("Double click", () => PcTools.NextDouble = true), Q("Click + hold", () => PcTools.NextDrag = true), Q("Scroll ▲", () => PcTools.Wheel(3)), Q("Scroll ▼", () => PcTools.Wheel(-3)),
            Q("Back", () => PcTools.Combo(0x12, 0x25)), Q("Close ✕", () => PcTools.Combo(0x12, 0x73)), Q("Switch", () => PcTools.Combo(0x12, 0x09)),
            Q("Start", () => PcTools.Tap(0x5B)), Q("Desktop", () => PcTools.Combo(0x5B, 0x44)), Q("Vol −", () => PcTools.Tap(0xAE)), Q("Vol +", () => PcTools.Tap(0xAF))));
        string[] rows = { "1234567890", "qwertyuiop", "asdfghjkl@", "zxcvbnm./-" };
        for (int i = 0; i < rows.Length; i++)
        {
            var line = new List<Border>();
            foreach (var ch in rows[i]) line.Add(Key(ch.ToString(), 1, () => Type(ch)));
            if (i == 0) line.Add(Key("⌫", 1.8, () => PcTools.Tap(0x08)));
            if (i == 1) line.Add(Key("Enter", 1.8, () => PcTools.Tap(0x0D)));
            if (i == 2) line.Add(Key("Tab", 1.8, () => PcTools.Tap(0x09)));
            if (i == 3) { shiftKey = Key("Shift", 1.8, () => { shift = !shift; Refresh(); }); ctrlKey = Key("Ctrl", 1.8, () => { ctrl = !ctrl; Refresh(); }); line.Insert(0, shiftKey); line.Add(ctrlKey); }
            col.Children.Add(Row(line.ToArray()));
        }
        col.Children.Add(Row(Key("Space", 7, () => PcTools.Tap(0x20)), Key("←", 1, () => PcTools.Tap(0x25)), Key("↑", 1, () => PcTools.Tap(0x26)), Key("↓", 1, () => PcTools.Tap(0x28)), Key("→", 1, () => PcTools.Tap(0x27)), Key("Esc", 1.8, () => PcTools.Tap(0x1B))));
        var glow = Glows[Math.Clamp(L.KbGlow, 0, Glows.Length - 1)].hex;
        Content = new Border { BorderBrush = Ui.B(glow == "" ? "#4A6FB5" : glow), BorderThickness = new Thickness(glow == "" ? 2 : 3), CornerRadius = new CornerRadius(14), Child = col };
        SizeToContent = SizeToContent.Height;
        Opened += (_, _) =>
        {
            try
            {
                var h = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
                if (h != IntPtr.Zero) SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000 | 0x80);   // never take the focus, no taskbar button
            }
            catch { }
            try
            {
                GetCursorPos(out var p);
                var sc = Screens.ScreenFromPoint(new PixelPoint(p.X, p.Y)) ?? Screens.Primary;
                if (sc != null)
                {
                    var k = sc.Scaling > 0 ? sc.Scaling : 1.0;
                    Position = new PixelPoint(sc.WorkingArea.X + (int)((sc.WorkingArea.Width - Width * k) / 2), sc.WorkingArea.Bottom - (int)(330 * k) - 20);
                }
            }
            catch { }
        };
        Refresh();
        Closed += (_, _) => { if (cur == this) cur = null; if (shift) PcTools.Hold(0x10, false); };
    }

    static StackPanel Row(params Control[] items) { var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var i in items) r.Children.Add(i); return r; }

    Border Q(string t, Action a) => Btn(t, 100, "#17335F", a, 15);
    Border Key(string t, double w, Action a) { var b = Btn(t, 62 * w, KeyColours[Math.Clamp(L.KbKeyColour, 0, KeyColours.Length - 1)].hex, a, 20); if (t.Length == 1 && char.IsLetter(t[0])) letters.Add((b, t, t.ToUpperInvariant())); return b; }
    Border Btn(string t, double w, string bg, Action a, double fs)
    {
        var gl = Glows[Math.Clamp(L.KbGlow, 0, Glows.Length - 1)].hex;
        var z = Sizes[Math.Clamp(L.KbSize, 0, Sizes.Length - 1)].k;
        var b = new Border { Width = w * z, Height = 46 * z, CornerRadius = new CornerRadius(9), Background = Ui.B(bg), BorderBrush = Ui.B(gl == "" ? "#3A4D70" : gl), BorderThickness = new Thickness(2),
            Child = new TextBlock { Text = t, FontFamily = new FontFamily(Fonts[Math.Clamp(L.KbFont, 0, Fonts.Length - 1)].font), FontSize = fs * z, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        b.PointerPressed += (_, e) => { a(); e.Handled = true; };
        return b;
    }

    void Type(char ch)
    {
        byte vk = ch switch { '@' => 0x32, '.' => 0xBE, '/' => 0xBF, '-' => 0xBD, _ => char.IsLetter(ch) ? (byte)char.ToUpperInvariant(ch) : (byte)ch };
        bool sh = shift || ch == '@';
        if (ctrl) PcTools.Hold(0x11, true);
        if (sh) PcTools.Hold(0x10, true);
        PcTools.Tap(vk);
        if (sh) PcTools.Hold(0x10, false);
        if (ctrl) { PcTools.Hold(0x11, false); ctrl = false; }
        if (shift) shift = false;   // Shift is for one key
        Refresh();
    }

    void Refresh()
    {
        foreach (var (b, lo, up) in letters) ((TextBlock)b.Child!).Text = (shift || L.KbLabels == 1) ? up : lo;
        if (shiftKey != null) shiftKey.Background = Ui.B(shift ? "#2A5FB8" : "#1B2A47");
        if (ctrlKey != null) ctrlKey.Background = Ui.B(ctrl ? "#2A5FB8" : "#1B2A47");
    }
}
