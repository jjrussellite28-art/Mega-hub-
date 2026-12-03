using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// The screen lock screen: enter the combo, make a new one, or get back in. Pad first; the same buttons work as keys.
// Button colour, glow and font follow the pad-keyboard look in Settings.
public class LockView : Grid, IKeyHandler
{
    enum Step { Enter, Make1, Make2, Word, Recover, WordCheck }
    readonly AppSettings s; readonly HintBar hints; readonly Action<bool> done;
    Step step; readonly List<string> combo = new(), first = new();
    string msg = ""; int recoverSel; bool busy;
    TextBox? box; OskPanel? osk;

    public LockView(AppSettings s, HintBar hints, bool make, Action<bool> done)
    {
        this.s = s; this.hints = hints; this.done = done;
        step = make ? Step.Make1 : Step.Enter;
        Background = Ui.B("#F2070E19");
        Build();
    }

    string Hex(string tok) => tok switch { "A" => "#3AAA5A", "X" => "#4678DC", "Y" => "#DCB93C", _ => PadKeyboard.KeyColours[Math.Clamp(s.KbKeyColour, 0, PadKeyboard.KeyColours.Length - 1)].hex };
    static string Face(string tok) => tok switch { "UP" => "▲", "DOWN" => "▼", "LEFT" => "◀", "RIGHT" => "▶", _ => tok };

    Border Pad(string tok, double size, bool click)
    {
        var glow = PadKeyboard.Glows[Math.Clamp(s.KbGlow, 0, PadKeyboard.Glows.Length - 1)].hex;
        var round = tok == "A" || tok == "X" || tok == "Y";
        var b = new Border
        {
            Width = tok.Length == 2 ? size * 1.25 : size, Height = size, CornerRadius = new CornerRadius(round ? size / 2 : 14), Background = Ui.B(Hex(tok)),
            BorderBrush = Ui.B(string.IsNullOrEmpty(glow) ? "#44FFFFFF" : glow), BorderThickness = new Thickness(string.IsNullOrEmpty(glow) ? 1 : 3), Margin = new Thickness(6),
            Child = new TextBlock { Text = Face(tok), FontFamily = new FontFamily(PadKeyboard.Fonts[Math.Clamp(s.KbFont, 0, PadKeyboard.Fonts.Length - 1)].font), FontSize = size * 0.42, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        if (!string.IsNullOrEmpty(glow)) b.BoxShadow = BoxShadows.Parse("0 0 14 0 " + glow);
        if (click) { b.Cursor = new Cursor(StandardCursorType.Hand); b.PointerPressed += (_, e) => { Press(tok); e.Handled = true; }; }
        return b;
    }

    void Build()
    {
        Children.Clear(); osk = null; box = null;
        var col = new StackPanel { Spacing = 14, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 760 };
        string title = step switch { Step.Enter => "Locked", Step.Make1 => "Make your combo", Step.Make2 => "Press it again to confirm", Step.Word => "Your own keyword", Step.Recover => "Forgot your combo?", _ => "Type your keyword" };
        string help = step switch
        {
            Step.Enter => s.LockScope == 1 ? "Settings are locked. Press your buttons." : "Screens and modes are locked. Press your buttons.",
            Step.Make1 => "Press 4 to 6 buttons, then press Start. B clears.",
            Step.Make2 => "Same buttons again, then press Start.",
            Step.Word => "A word or phrase only you know. It is a way back in if you forget the combo. Leave it empty to skip.",
            Step.Recover => "Pick a way back in.",
            _ => "Type it, then choose Done.",
        };
        col.Children.Add(Ui.Text(title, 42, true));
        var h = Ui.Text(help, 18, false, "#CFE0F5"); h.TextWrapping = TextWrapping.Wrap; col.Children.Add(h);
        if (step is Step.Enter or Step.Make1 or Step.Make2)
        {
            int total = step == Step.Enter ? Math.Max(s.LockLen, 4) : 6;
            var dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6) };
            for (int i = 0; i < total; i++) dots.Children.Add(new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(7), Background = Ui.B(i < combo.Count ? "#3AAA5A" : "#22355A"), BorderBrush = Ui.B("#2A3B5C"), BorderThickness = new Thickness(2) });
            col.Children.Add(dots);
            var r1 = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var t in new[] { "A", "X", "Y", "LB", "RB" }) r1.Children.Add(Pad(t, 84, true));
            var r2 = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var t in new[] { "UP", "DOWN", "LEFT", "RIGHT" }) r2.Children.Add(Pad(t, 84, true));
            col.Children.Add(r1); col.Children.Add(r2);
            col.Children.Add(Ui.Text("Keyboard: Enter = A, X, Y, Page Up = LB, Page Down = RB, arrow keys", 14, false, "#9DB8E8"));
        }
        if (step == Step.Recover)
        {
            var rows = new[] { ("Windows PIN", "The Windows \"Verify it's you\" box. Same PIN you sign in with."), ("My keyword", string.IsNullOrEmpty(s.LockKeyword) ? "No keyword was set." : "Type the word you chose."), ("My phone", "Open Mega Mobile > Screens > Reset the lock.") };
            for (int i = 0; i < rows.Length; i++)
            {
                var sp = new StackPanel(); sp.Children.Add(Ui.Text(rows[i].Item1, 22, true)); sp.Children.Add(Ui.Text(rows[i].Item2, 14, false, "#AAFFFFFF"));
                int idx = i;
                var b = new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = sp, Background = Ui.B(i == recoverSel ? "#552A4A86" : "#221B2A47"), BorderBrush = Ui.B(i == recoverSel ? "#69B8FF" : "#2A3B5C"), Cursor = new Cursor(StandardCursorType.Hand) };
                b.PointerPressed += (_, e) => { recoverSel = idx; RecoverGo(); e.Handled = true; };
                col.Children.Add(b);
            }
        }
        if (step is Step.Word or Step.WordCheck)
        {
            box = new TextBox { FontSize = 22, PasswordChar = step == Step.WordCheck ? '•' : '\0', MinWidth = 420 };
            box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; WordDone(); } else if (e.Key == Key.Escape) { e.Handled = true; Back(); } };
            col.Children.Add(box);
            osk = new OskPanel(box, WordDone, Back); col.Children.Add(osk);
            Dispatcher.UIThread.Post(() => box.Focus());
        }
        var m = Ui.Text(msg, 18, true, "#F5C542"); m.TextWrapping = TextWrapping.Wrap; col.Children.Add(m);
        Children.Add(col);
        if (step is Step.Word or Step.WordCheck) hints.Set(("A", "Enter", "Type"), ("B", "Esc", "Back"));
        else if (step == Step.Recover) hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Back"), ("▲▼", "↑↓", "Move"));
        else if (step == Step.Enter) hints.Set(("A", "Enter", "Button"), ("B", "Esc", "Leave"), ("≡", "S", "Forgot?"));
        else hints.Set(("A", "Enter", "Button"), ("B", "Esc", "Clear / leave"), ("≡", "S", "Done"));
    }

    void Press(string tok)
    {
        if (busy) return;
        msg = "";
        if (step == Step.Enter)
        {
            if (ScreenLock.WaitSeconds() > 0) { msg = "Too many tries. Wait " + ScreenLock.WaitSeconds() + " seconds."; Build(); return; }
            combo.Add(tok);
            if (combo.Count >= Math.Max(s.LockLen, 1))
            {
                if (ScreenLock.CheckCombo(s, combo)) { ScreenLock.Open(s); done(true); return; }
                combo.Clear(); msg = ScreenLock.WaitSeconds() > 0 ? "Too many tries. Wait a minute." : "Not it. Try again.";
            }
        }
        else if (step is Step.Make1 or Step.Make2) { if (combo.Count < 6) combo.Add(tok); }
        Build();
    }

    void Back()
    {
        msg = "";
        if (step is Step.Enter) { done(false); return; }
        if (step is Step.Make1 or Step.Make2) { if (combo.Count > 0) { combo.Clear(); Build(); } else done(false); return; }
        if (step == Step.Word) { step = Step.Make2; combo.Clear(); combo.AddRange(first); Build(); return; }
        step = Step.Enter; combo.Clear(); Build();
    }

    void StartKey()
    {
        msg = "";
        if (step == Step.Enter) { step = Step.Recover; recoverSel = 0; combo.Clear(); Build(); return; }
        if (step == Step.Make1)
        {
            if (combo.Count < 4) { msg = "Use at least 4 buttons."; Build(); return; }
            first.Clear(); first.AddRange(combo); combo.Clear(); step = Step.Make2; Build();
        }
        else if (step == Step.Make2)
        {
            if (!combo.SequenceEqual(first)) { msg = "That was different. Start again."; combo.Clear(); first.Clear(); step = Step.Make1; Build(); return; }
            step = Step.Word; Build();
        }
    }

    void WordDone()
    {
        var w = box?.Text ?? "";
        if (step == Step.Word) { ScreenLock.Save(s, first, w); done(true); return; }
        if (ScreenLock.CheckKeyword(s, w)) { Reopen(); return; }
        msg = ScreenLock.WaitSeconds() > 0 ? "Too many tries. Wait a minute." : "Not the keyword."; Build();
    }

    // back in through Windows PIN or keyword: make a new combo
    void Reopen() { combo.Clear(); first.Clear(); step = Step.Make1; msg = "You are in. Make a new combo."; Build(); }

    async void RecoverGo()
    {
        msg = "";
        if (recoverSel == 0)
        {
            busy = true; msg = "Use the Windows box that just opened..."; Build();
            var r = await ScreenLock.WindowsPin();
            busy = false;
            if (r == 0) { Reopen(); return; }
            msg = r == 2 ? "Windows PIN is not available here. Use your keyword or your phone." : "That did not work.";
            Build();
        }
        else if (recoverSel == 1)
        {
            if (string.IsNullOrEmpty(s.LockKeyword)) { msg = "No keyword was set. Use the Windows PIN or your phone."; Build(); return; }
            step = Step.WordCheck; Build();
        }
        else { msg = "On your phone: Mega Mobile > Screens > Reset the lock."; Build(); }
    }

    public void OnKey(Key key)
    {
        if (osk != null) { osk.OnKey(key); return; }
        if (step == Step.Recover)
        {
            if (key == Key.Up) { recoverSel = Math.Max(0, recoverSel - 1); Build(); }
            else if (key == Key.Down) { recoverSel = Math.Min(2, recoverSel + 1); Build(); }
            else if (key == Key.Enter) RecoverGo();
            else if (key == Key.Escape) Back();
            return;
        }
        switch (key)
        {
            case Key.Enter: Press("A"); break;
            case Key.X: Press("X"); break;
            case Key.Y: Press("Y"); break;
            case Key.PageUp: Press("LB"); break;
            case Key.PageDown: Press("RB"); break;
            case Key.Up: Press("UP"); break;
            case Key.Down: Press("DOWN"); break;
            case Key.Left: Press("LEFT"); break;
            case Key.Right: Press("RIGHT"); break;
            case Key.S: StartKey(); break;
            case Key.Escape: Back(); break;
        }
    }
}
