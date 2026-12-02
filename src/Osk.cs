using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// On-screen keyboard that types into a TextBox. Works with the controller (D-pad + A), the mouse and touch.
public class OskPanel : Border, IKeyHandler
{
    static readonly string[] Rows = { "1234567890", "qwertyuiop", "asdfghjkl-", "zxcvbnm._/", ":@#?&=+%~!" };
    static readonly string[] Special = { "Shift", "Space", "Delete", "Clear", "Paste", "Done", "Cancel" };
    readonly TextBox box;
    readonly Action done, cancel;
    readonly List<List<(string label, Border b)>> grid = new();
    int r, c;
    bool shift;

    public OskPanel(TextBox box, Action done, Action cancel)
    {
        this.box = box; this.done = done; this.cancel = cancel;
        Margin = new Thickness(0, 12, 0, 0); Padding = new Thickness(14); CornerRadius = new CornerRadius(14);
        Background = Ui.B("#E60B182A"); BorderBrush = Ui.B("#558BC4FF"); BorderThickness = new Thickness(1);
        HorizontalAlignment = HorizontalAlignment.Left;
        var col = new StackPanel { Spacing = 6 };
        foreach (var row in Rows) col.Children.Add(Line(row.Select(ch => ch.ToString()).ToList()));
        var spec = Special.ToList();
        if (box.PasswordChar != '\0') spec.Insert(5, "Show");   // hidden field: a button to reveal it for a moment
        col.Children.Add(Line(spec, 92));
        Child = col;
        Paint();
    }

    StackPanel Line(List<string> labels, double w = 52)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var list = new List<(string, Border)>();
        foreach (var l in labels)
        {
            var b = new Border { Width = w, Height = 44, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand),
                Child = new TextBlock { Text = l, FontSize = 17, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            var label = l;
            b.PointerPressed += (_, e) => { Select(label); e.Handled = true; };
            list.Add((l, b)); sp.Children.Add(b);
        }
        grid.Add(list);
        return sp;
    }

    void Select(string label)
    {
        for (int i = 0; i < grid.Count; i++) for (int j = 0; j < grid[i].Count; j++) if (grid[i][j].label == label) { r = i; c = j; }
        Press();
    }

    void Paint()
    {
        for (int i = 0; i < grid.Count; i++)
            for (int j = 0; j < grid[i].Count; j++)
            {
                bool on = i == r && j == c;
                grid[i][j].b.Background = Ui.B(on ? "#F02E5AA8" : "#CC1A2A48");
                grid[i][j].b.BorderBrush = Ui.B(on ? "#69B8FF" : "#22FFFFFF");
                if (grid[i][j].b.Child is TextBlock t && t.Text is { Length: 1 } s && char.IsLetter(s[0])) t.Text = shift ? s.ToUpperInvariant() : s.ToLowerInvariant();
            }
    }

    void Insert(string s)
    {
        var t = box.Text ?? "";
        box.Text = t + s;
        box.CaretIndex = box.Text.Length;
    }

    async Task PasteAsync()
    {
        try
        {
            var cb = TopLevel.GetTopLevel(this)?.Clipboard;
            var t = cb == null ? null : await cb.GetTextAsync();
            if (!string.IsNullOrEmpty(t)) Insert(t.Replace("\r", "").Replace("\n", ""));
        }
        catch { }
    }

    void Press()
    {
        var l = grid[r][c].label;
        switch (l)
        {
            case "Shift": shift = !shift; break;
            case "Space": Insert(" "); break;
            case "Delete": { var t = box.Text ?? ""; if (t.Length > 0) box.Text = t.Substring(0, t.Length - 1); break; }
            case "Clear": box.Text = ""; break;
            case "Paste": _ = PasteAsync(); break;
            case "Show": box.PasswordChar = box.PasswordChar == '\0' ? '•' : '\0'; break;
            case "Done": done(); return;
            case "Cancel": cancel(); return;
            default: Insert(shift && char.IsLetter(l[0]) ? l.ToUpperInvariant() : l); if (shift) shift = false; break;
        }
        Paint();
    }

    public void OnKey(Key key)
    {
        if (key == Key.Escape) { cancel(); return; }
        if (key == Key.Right) c = Math.Min(grid[r].Count - 1, c + 1);
        else if (key == Key.Left) c = Math.Max(0, c - 1);
        else if (key == Key.Down) { r = Math.Min(grid.Count - 1, r + 1); c = Math.Min(c, grid[r].Count - 1); }
        else if (key == Key.Up) { r = Math.Max(0, r - 1); c = Math.Min(c, grid[r].Count - 1); }
        else if (key == Key.Enter) { Press(); return; }
        else if (key == Key.Y) { shift = !shift; }
        else return;
        Paint();
    }
}
