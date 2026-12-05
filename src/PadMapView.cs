using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// What the pad buttons do while the pad is a mouse (away from Mega Hub +). Every action can be on one button only, so no two buttons ever share a job.
public static class PadActions
{
    public static readonly (string id, string name)[] All =
    {
        ("none", "Nothing"), ("esc", "Back out (Esc)"), ("enter", "Enter"), ("close", "Close the window (Alt+F4)"), ("win", "Windows / Start key"), ("switch", "Switch window (Alt+Tab)"),
        ("desktop", "Show the desktop (Win+D)"), ("keyboard", "Open the pad keyboard"), ("rightclick", "Right click"), ("backspace", "Backspace"), ("space", "Space"), ("tab", "Tab"),
    };
    public static readonly (string btn, string name, string def)[] Buttons =
    {
        ("B", "B", "esc"), ("X", "X", "none"), ("Y", "Y", "close"), ("Menu", "Menu (≡)", "win"), ("View", "View (⧉)", "switch"),
    };
    public static string Name(string id) => All.FirstOrDefault(a => a.id == id).name ?? "Nothing";
    public static string Get(AppSettings? s, string btn)
    {
        var def = Buttons.First(b => b.btn == btn).def;
        return s != null && s.PadMap.TryGetValue(btn, out var v) && All.Any(a => a.id == v) ? v : def;
    }
    // gives the button a new action; if another button had it, that one takes this button's old action (a swap)
    public static void Set(AppSettings s, string btn, string id)
    {
        var old = Get(s, btn);
        if (id != "none")
            foreach (var b in Buttons)
                if (b.btn != btn && Get(s, b.btn) == id) s.PadMap[b.btn] = old;
        s.PadMap[btn] = id;
        s.Save();
    }
    public static void Reset(AppSettings s) { s.PadMap.Clear(); s.Save(); }
}

public class PadMapView : Grid, IKeyHandler
{
    readonly AppSettings s;
    readonly Action back;
    readonly List<Border> rows = new();
    readonly List<TextBlock> vals = new();
    readonly TextBlock notice = Ui.Text("", 16, false, "#FFD0A0");
    int sel;

    public PadMapView(AppSettings s, Action back, HintBar hints)
    {
        this.s = s; this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 60) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock, back));
        var title = Ui.Text("Pad buttons", 30, true); title.Margin = new Thickness(0, 22, 0, 2);
        var sub = Ui.Text("What each button does while the pad is your mouse in Windows and other programs. Left / right changes it. A button can only have one job: if you give it a job another button has, the two swap.", 15, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 1000;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);

        var list = new StackPanel { Spacing = 10, Margin = new Thickness(0, 22, 0, 0), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var b in PadActions.Buttons)
        {
            var tag = new Border { Width = 96, Height = 44, CornerRadius = new CornerRadius(10), Background = Ui.Grad("#2E7BD6", "#1E3E7A"), Child = Ui.Text(b.name, 18, true) };
            ((TextBlock)tag.Child).HorizontalAlignment = HorizontalAlignment.Center; ((TextBlock)tag.Child).VerticalAlignment = VerticalAlignment.Center;
            var v = Ui.Text("", 20, true); v.VerticalAlignment = VerticalAlignment.Center; vals.Add(v);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 22 };
            line.Children.Add(tag); line.Children.Add(v);
            int idx = rows.Count;
            var row = new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = line, Cursor = new Cursor(StandardCursorType.Hand) };
            row.PointerPressed += (_, e) => { sel = idx; Cycle(1); e.Handled = true; };
            row.PointerEntered += (_, _) => { sel = idx; Paint(); };
            rows.Add(row); list.Children.Add(row);
        }
        var fixedNote = Ui.Text("Fixed buttons: right trigger = click, left trigger = options bar, A = opens the keyboard on a search box, LB = slow pointer, RB = fast pointer, right stick = scroll, both stick clicks = pad mouse on / off.", 14, false, "#99FFFFFF");
        fixedNote.TextWrapping = TextWrapping.Wrap; fixedNote.Margin = new Thickness(4, 8, 0, 0);
        list.Children.Add(fixedNote);
        var reset = new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Child = Ui.Text("Back to the normal buttons", 19, true), Cursor = new Cursor(StandardCursorType.Hand) };
        reset.PointerPressed += (_, e) => { sel = rows.Count - 1; Reset(); e.Handled = true; };
        reset.PointerEntered += (_, _) => { sel = rows.Count - 1; Paint(); };
        rows.Add(reset); list.Children.Add(reset);
        Grid.SetRow(list, 2); page.Children.Add(list);
        notice.Margin = new Thickness(4, 8, 0, 0);
        Grid.SetRow(notice, 3); page.Children.Add(notice);
        Children.Add(page);
        Refresh();
        hints.Set(("◀▶", "Left", "Change"), ("A", "Enter", "Change"), ("B", "Esc", "Back"));
    }

    void Refresh()
    {
        for (int i = 0; i < PadActions.Buttons.Length; i++) vals[i].Text = PadActions.Name(PadActions.Get(s, PadActions.Buttons[i].btn));
        Paint();
    }

    void Paint()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == sel;
            rows[i].Background = on ? Ui.Grad("#F0265888", "#F0193956") : Ui.B("#CC101C30");
            rows[i].BorderBrush = Ui.B(on ? "#79BDFF" : "#33FFFFFF");
            rows[i].BoxShadow = on ? BoxShadows.Parse("0 0 18 2 #409AFF88") : default;
        }
    }

    void Reset() { PadActions.Reset(s); notice.Text = "Back to the normal buttons."; Refresh(); }

    void Cycle(int dir)
    {
        if (sel >= PadActions.Buttons.Length) { Reset(); return; }
        var btn = PadActions.Buttons[sel].btn;
        int i = Array.FindIndex(PadActions.All, a => a.id == PadActions.Get(s, btn));
        i = (i + dir + PadActions.All.Length) % PadActions.All.Length;
        PadActions.Set(s, btn, PadActions.All[i].id);
        notice.Text = "";
        Refresh();
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.Up) sel = Math.Max(0, sel - 1);
        else if (key == Key.Down) sel = Math.Min(rows.Count - 1, sel + 1);
        else if (key == Key.Left) Cycle(-1);
        else if (key == Key.Right || key == Key.Enter || key == Key.Space) Cycle(1);
        else return;
        Paint();
    }
}
