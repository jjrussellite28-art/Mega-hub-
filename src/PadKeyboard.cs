using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Steam-style on-screen keyboard and options bar. Both float over any program, never take the focus (what you type goes to the program in front)
// and are driven by the pad: D-pad / left stick moves between keys, A types, X backspace, Y space, LB shift, RB symbols, Start Enter, B closes.
public class PadKeyboard : Window
{
    static PadKeyboard? cur, curBar;
    public static bool Active => cur != null || curBar != null;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

    // the look, chosen in Settings › Controller › Pad keyboard look (default: blue)
    public static readonly (string name, string hex)[] KeyColours = { ("Deep navy", "#1B2A47"), ("Black", "#14161C"), ("Slate", "#2B3342"), ("Purple", "#2E2250"), ("Forest", "#17372A"), ("Crimson", "#4A1B25") };
    public static readonly (string name, string hex)[] Glows = { ("Off", ""), ("Blue", "#69B8FF"), ("Green", "#3DDC84"), ("Red", "#FF4D5E"), ("Purple", "#B07CFF"), ("Amber", "#FFC24A"), ("White", "#FFFFFF") };
    public static readonly (string name, string font)[] Fonts = { ("Segoe UI (default)", "Segoe UI"), ("Bahnschrift (sporty)", "Bahnschrift"), ("Consolas (code)", "Consolas"), ("Segoe UI Black (bold)", "Segoe UI Black"), ("Comic Sans (fun)", "Comic Sans MS") };
    public static readonly string[] LabelStyles = { "Small letters (q w e)", "Capital letters (Q W E)" };
    public static readonly (string name, double k)[] Sizes = { ("Small", 0.85), ("Normal", 1.0), ("Big", 1.2) };
    static AppSettings L = new();

    // ---- opening
    public static void OpenKeyboard()
    {
        if (!OperatingSystem.IsWindows() || cur != null) return;
        curBar?.Close();
        fresh = true; cur = new PadKeyboard(false); cur.Show();
    }
    public static void OpenBar()
    {
        if (!OperatingSystem.IsWindows() || curBar != null) return;
        cur?.Close();
        fresh = true; curBar = new PadKeyboard(true); curBar.Show();
    }
    public static void Toggle() { if (cur != null) cur.Close(); else OpenKeyboard(); }
    public static void CloseAll() { cur?.Close(); curBar?.Close(); }

    // opens by itself when a Mega Hub + text box gets the focus through the pad (A) or a pad-mouse click (right trigger)
    static long lastPush;
    public static void Hook()
    {
        InputElement.GotFocusEvent.AddClassHandler<TextBox>((tb, _) =>
        {
            if (!tb.IsEffectivelyVisible || tb.IsReadOnly) return;
            if (Environment.TickCount64 - lastPush < 700) Dispatcher.UIThread.Post(OpenKeyboard);
        });
    }

    // ---- pad input, called every tick from the pad-mouse thread
    static ushort prev; static int dirWas; static long nextMove; static bool fresh;
    public static void Note(ushort b, byte rt) { if ((b & 0x1000) != 0 || rt > 100) lastPush = Environment.TickCount64; }
    public static void Pad(ushort b, short lx, short ly)
    {
        var t = cur ?? curBar; if (t == null) return;
        if (fresh) { fresh = false; prev = b; dirWas = 0; return; }
        ushort down = (ushort)(b & ~prev); prev = b;
        int ax = Math.Abs((int)lx), ay = Math.Abs((int)ly);
        int dir = (b & 0x0004) != 0 ? 1 : (b & 0x0008) != 0 ? 2 : (b & 0x0001) != 0 ? 3 : (b & 0x0002) != 0 ? 4
            : Math.Max(ax, ay) < 16000 ? 0 : ax >= ay ? (lx < 0 ? 1 : 2) : (ly > 0 ? 3 : 4);
        long now = Environment.TickCount64;
        if (dir == 0) dirWas = 0;
        else if (dir != dirWas) { dirWas = dir; nextMove = now + 380; Dispatcher.UIThread.Post(() => t.Move(dir)); }
        else if (now >= nextMove) { nextMove = now + 90; Dispatcher.UIThread.Post(() => t.Move(dir)); }
        if ((down & 0x2000) != 0) { Dispatcher.UIThread.Post(t.Close); return; }          // B closes
        if ((down & 0x1000) != 0) Dispatcher.UIThread.Post(t.Press);                      // A
        if (t.isBar) return;
        if ((down & 0x4000) != 0) PcTools.Tap(0x08);                                       // X = backspace
        if ((down & 0x8000) != 0) PcTools.Tap(0x20);                                       // Y = space
        if ((down & 0x0010) != 0) PcTools.Tap(0x0D);                                       // Start = Enter
        if ((down & 0x0100) != 0) Dispatcher.UIThread.Post(() => { t.shift = !t.shift; t.Refresh(); });   // LB = shift
        if ((down & 0x0200) != 0) Dispatcher.UIThread.Post(() => { t.sym = !t.sym; t.Refresh(); });       // RB = symbols
    }

    // ---- the window
    readonly bool isBar;
    bool shift, sym, caps, ctrl, alt, win;
    class K { public Border B = null!; public TextBlock T = null!; public string Lo = "", Up = "", Kind = ""; public byte Vk; public bool NeedShift; public double W, Cx; public Action? Act; public bool Keep; }
    readonly List<List<K>> rows = new();
    int sr, sc;

    PadKeyboard(bool bar)
    {
        isBar = bar;
        L = AppSettings.Load();
        Title = bar ? "Mega Hub + options" : "Mega Hub + keyboard";
        SystemDecorations = SystemDecorations.None;
        Topmost = true; ShowActivated = false; ShowInTaskbar = false; CanResize = false;
        Background = Ui.B("#F00C1830");
        WindowStartupLocation = WindowStartupLocation.Manual;
        var z = Sizes[Math.Clamp(L.KbSize, 0, Sizes.Length - 1)].k;
        var scr = Screens.Primary; double scale = 1;
        try { GetCursorPos(out var p); scr = Screens.ScreenFromPoint(new PixelPoint(p.X, p.Y)) ?? Screens.Primary; scale = scr?.Scaling > 0 ? scr!.Scaling : 1; } catch { }
        double screenW = scr != null ? scr.WorkingArea.Width / scale : 1280;
        double u = Math.Min((screenW - 48) / 15.0, 108 * z), kh = Math.Max(34, u * 0.62);
        if (bar) BuildBar(u, kh); else BuildKeys(u, kh);
        double h = 44 + rows.Count * (kh + 5) + 28;
        double w = bar ? Math.Min(screenW - 24, 15 * u + 32) : 15 * u + 32;
        Width = w; Height = h;
        var glow = Glows[Math.Clamp(L.KbGlow, 0, Glows.Length - 1)].hex;
        Content = new Border { BorderBrush = Ui.B(glow == "" ? "#4A6FB5" : glow), BorderThickness = new Thickness(glow == "" ? 2 : 3), CornerRadius = new CornerRadius(14), Child = panel };
        Opened += (_, _) =>
        {
            try { var hd = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero; if (hd != IntPtr.Zero) SetWindowLong(hd, -20, GetWindowLong(hd, -20) | 0x08000000 | 0x80); } catch { }
            try
            {
                if (scr != null) Position = new PixelPoint(scr.WorkingArea.X + (int)((scr.WorkingArea.Width - w * scale) / 2), scr.WorkingArea.Bottom - (int)(h * scale) - 6);
            }
            catch { }
        };
        sr = bar ? 0 : 2; sc = 0; if (!bar) sc = rows[2].FindIndex(k => k.Lo == "g");
        Refresh();
        Closed += (_, _) => { if (cur == this) cur = null; if (curBar == this) curBar = null; };
    }

    StackPanel panel = new();
    string KeyHex => KeyColours[Math.Clamp(L.KbKeyColour, 0, KeyColours.Length - 1)].hex;
    string GlowHex { get { var g = Glows[Math.Clamp(L.KbGlow, 0, Glows.Length - 1)].hex; return g == "" ? "#69B8FF" : g; } }

    void Header(string left, string right)
    {
        var head = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        head.Children.Add(Ui.Text(left, 17, true, "#69B8FF"));
        var hint = Ui.Text(right, 13, false, "#B3FFFFFF"); hint.HorizontalAlignment = HorizontalAlignment.Right; hint.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(hint); panel.Children.Add(head);
    }

    K Add(List<K> line, string lo, string up, byte vk, double w, double u, double kh, Action? act = null, string kind = "", bool needShift = false, bool keep = false)
    {
        var fs = Math.Clamp(kh * 0.38, 13, 30);
        var t = new TextBlock { Text = lo, FontFamily = new FontFamily(Fonts[Math.Clamp(L.KbFont, 0, Fonts.Length - 1)].font), FontSize = fs, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var b = new Border { Width = w * u - 4, Height = kh, CornerRadius = new CornerRadius(9), Background = Ui.B(KeyHex), BorderBrush = Ui.B("#3A4D70"), BorderThickness = new Thickness(2), Child = t };
        var k = new K { B = b, T = t, Lo = lo, Up = up, Vk = vk, W = w, Act = act, Kind = kind, NeedShift = needShift, Keep = keep };
        b.PointerPressed += (_, e) => { sr = rows.FindIndex(r => r.Contains(k)); sc = Math.Max(0, rows[Math.Max(0, sr)].IndexOf(k)); Press(); e.Handled = true; };
        line.Add(k); return k;
    }

    static StackPanel RowPanel(List<K> line) { var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1) }; foreach (var k in line) r.Children.Add(k.B); return r; }

    void BuildKeys(double u, double kh)
    {
        panel.Margin = new Thickness(16, 10, 16, 8);
        Header("Mega Hub +  ·  keyboard", "A type   X ⌫   Y space   LB shift   RB symbols   Start Enter   B close");
        // (label, symbol label, vk, needs shift on its own)
        void Chars(List<K> line, string keys, string syms, byte[] vks) { for (int i = 0; i < keys.Length; i++) Add(line, keys[i].ToString(), syms[i].ToString(), vks[i], 1, u, kh, kind: "ch"); }
        var r0 = new List<K>(); Chars(r0, "`1234567890-=", "~!@#$%^&*()_+", new byte[] { 0xC0, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30, 0xBD, 0xBB });
        Add(r0, "⌫", "⌫", 0x08, 2, u, kh, kind: "key");
        var r1 = new List<K>(); Add(r1, "Tab", "Tab", 0x09, 1.5, u, kh, kind: "key");
        Chars(r1, "qwertyuiop[]", "QWERTYUIOP{}", new byte[] { 0x51, 0x57, 0x45, 0x52, 0x54, 0x59, 0x55, 0x49, 0x4F, 0x50, 0xDB, 0xDD });
        Add(r1, "\\", "|", 0xDC, 1.5, u, kh, kind: "ch");
        var r2 = new List<K>(); Add(r2, "Caps", "Caps", 0x14, 1.75, u, kh, kind: "caps");
        Chars(r2, "asdfghjkl;'", "ASDFGHJKL:\"", new byte[] { 0x41, 0x53, 0x44, 0x46, 0x47, 0x48, 0x4A, 0x4B, 0x4C, 0xBA, 0xDE });
        Add(r2, "Enter", "Enter", 0x0D, 2.25, u, kh, kind: "key");
        var r3 = new List<K>(); Add(r3, "Shift", "Shift", 0, 2, u, kh, kind: "shift");
        Chars(r3, "zxcvbnm,./", "ZXCVBNM<>?", new byte[] { 0x5A, 0x58, 0x43, 0x56, 0x42, 0x4E, 0x4D, 0xBC, 0xBE, 0xBF });
        Add(r3, "?", "?", 0xBF, 1, u, kh, kind: "ch", needShift: true);
        Add(r3, "Shift", "Shift", 0, 2, u, kh, kind: "shift");
        var r4 = new List<K>();
        Add(r4, "Ctrl", "Ctrl", 0x11, 1.25, u, kh, kind: "ctrl"); Add(r4, "Win", "Win", 0x5B, 1.25, u, kh, kind: "win"); Add(r4, "Alt", "Alt", 0x12, 1.25, u, kh, kind: "alt");
        Add(r4, "Space", "Space", 0x20, 4.75, u, kh, kind: "key"); Add(r4, "Alt", "Alt", 0x12, 1.25, u, kh, kind: "alt");
        Add(r4, "←", "←", 0x25, 1, u, kh, kind: "key"); Add(r4, "↑", "↑", 0x26, 1, u, kh, kind: "key"); Add(r4, "↓", "↓", 0x28, 1, u, kh, kind: "key"); Add(r4, "→", "→", 0x27, 1, u, kh, kind: "key");
        Add(r4, "Esc", "Esc", 0x1B, 1.25, u, kh, kind: "key");
        foreach (var r in new[] { r0, r1, r2, r3, r4 }) { double x = 0; foreach (var k in r) { k.Cx = x + k.W / 2; x += k.W; } rows.Add(r); panel.Children.Add(RowPanel(r)); }
    }

    void BuildBar(double u, double kh)
    {
        panel.Margin = new Thickness(16, 10, 16, 8);
        Header("Mega Hub +  ·  options", "D-pad move   A choose   B close   (right trigger clicks)");
        (string, Action, bool)[] items =
        {
            ("Double click", () => PcTools.NextDouble = true, false), ("Click + hold", () => PcTools.NextDrag = true, false), ("Right click", () => PcTools.NextRight = true, false),
            ("Scroll ▲", () => PcTools.Wheel(3), true), ("Scroll ▼", () => PcTools.Wheel(-3), true), ("Back", () => PcTools.Combo(0x12, 0x25), false),
            ("Close ✕", () => PcTools.Combo(0x12, 0x73), false), ("Switch", () => PcTools.Combo(0x12, 0x09), false), ("Start", () => PcTools.Tap(0x5B), false),
            ("Desktop", () => PcTools.Combo(0x5B, 0x44), false), ("Vol −", () => PcTools.Tap(0xAE), true), ("Vol +", () => PcTools.Tap(0xAF), true),
        };
        for (int r = 0; r < 2; r++)
        {
            var line = new List<K>();
            for (int i = r * 6; i < r * 6 + 6; i++) Add(line, items[i].Item1, items[i].Item1, 0, 2.5, u, kh, items[i].Item2, "act", keep: items[i].Item3);
            double x = 0; foreach (var k in line) { k.Cx = x + k.W / 2; x += k.W; }
            rows.Add(line); panel.Children.Add(RowPanel(line));
        }
    }

    // ---- navigation
    void Move(int dir)
    {
        if (rows.Count == 0) return;
        if (dir == 1) sc = Math.Max(0, sc - 1);
        else if (dir == 2) sc = Math.Min(rows[sr].Count - 1, sc + 1);
        else
        {
            double cx = rows[sr][sc].Cx; sr = Math.Clamp(sr + (dir == 3 ? -1 : 1), 0, rows.Count - 1);
            int best = 0; double bd = 1e9; for (int i = 0; i < rows[sr].Count; i++) { var d = Math.Abs(rows[sr][i].Cx - cx); if (d < bd) { bd = d; best = i; } }
            sc = best;
        }
        Refresh();
    }

    void Press()
    {
        if (rows.Count == 0) return;
        sr = Math.Clamp(sr, 0, rows.Count - 1); sc = Math.Clamp(sc, 0, rows[sr].Count - 1);
        var k = rows[sr][sc];
        switch (k.Kind)
        {
            case "act": k.Act?.Invoke(); if (!k.Keep) Close(); return;
            case "shift": shift = !shift; break;
            case "caps": PcTools.Tap(0x14); caps = !caps; break;
            case "ctrl": ctrl = !ctrl; break;
            case "alt": alt = !alt; break;
            case "win": win = !win; break;
            case "ch": TypeKey(k); break;
            default: PcTools.Tap(k.Vk); break;
        }
        Refresh();
    }

    void TypeKey(K k)
    {
        bool letter = k.Lo.Length == 1 && char.IsLetter(k.Lo[0]);
        bool sh = k.NeedShift || shift || (sym && !letter);
        if (ctrl) PcTools.Hold(0x11, true);
        if (alt) PcTools.Hold(0x12, true);
        if (win) PcTools.Hold(0x5B, true);
        if (sh) PcTools.Hold(0x10, true);
        PcTools.Tap(k.Vk);
        if (sh) PcTools.Hold(0x10, false);
        if (win) PcTools.Hold(0x5B, false);
        if (alt) PcTools.Hold(0x12, false);
        if (ctrl) PcTools.Hold(0x11, false);
        shift = ctrl = alt = win = sym = false;
    }

    void Refresh()
    {
        var gl = GlowHex;
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < rows[r].Count; c++)
            {
                var k = rows[r][c]; bool selected = r == sr && c == sc;
                bool letter = k.Lo.Length == 1 && char.IsLetter(k.Lo[0]);
                bool up = letter ? (shift ^ caps) || L.KbLabels == 1 : (shift || sym);
                if (k.Kind == "ch") k.T.Text = k.Lo == "?" ? "?" : (up ? k.Up : k.Lo);
                bool on = (k.Kind == "shift" && shift) || (k.Kind == "caps" && caps) || (k.Kind == "ctrl" && ctrl) || (k.Kind == "alt" && alt) || (k.Kind == "win" && win);
                k.B.Background = Ui.B(selected ? "#2A5FB8" : on ? "#244E96" : KeyHex);
                k.B.BorderBrush = Ui.B(selected ? gl : on ? "#69B8FF" : "#3A4D70");
                k.B.BorderThickness = new Thickness(selected ? 4 : 2);
                k.B.RenderTransform = selected ? new ScaleTransform(1.06, 1.06) : null;
                k.B.ZIndex = selected ? 5 : 0;
            }
    }
}
