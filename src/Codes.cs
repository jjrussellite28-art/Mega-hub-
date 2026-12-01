using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

public record CodeInfo(string Code, string Note);

// Shortcut words: type # and a word anywhere in the app. Built-ins plus your own (CustomCodes in settings).
public static class Codes
{
    public static readonly CodeInfo[] BuiltIn =
    {
        new("home", "Go to the home screen"),
        new("apps", "Open your Apps"),
        new("settings", "Open Settings"),
        new("codes", "Show this list of shortcut words"),
        new("shell", "Switch between App mode and Shell mode"),
        new("update", "Open Settings › Power to update"),
        new("credits", "Show the credits"),
        new("web", "Open the built-in browser"),
        new("mouse", "Turn the controller mouse on or off"),
        new("shot", "Take a screenshot (saved in Pictures › Mega Hub +)"),
        new("kill", "Close Mega Hub + right away. Nothing is deleted"),
    };

    // runs a word; returns false when nobody knows it
    public static bool Run(string raw, AppSettings st, Action<string> act, Action<string> say)
    {
        var code = raw.Trim().TrimStart('#').Trim().ToLowerInvariant();
        if (code.Length == 0) return false;
        if (BuiltIn.Any(b => b.Code == code)) { act(code); return true; }
        var c = st.CustomCodes.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (c == null) return false;
        var a = c.Action.Trim();
        if (a.StartsWith("say:", StringComparison.OrdinalIgnoreCase)) say(a.Substring(4).Trim());
        else if (a.StartsWith("open:", StringComparison.OrdinalIgnoreCase)) act(a.Substring(5).Trim().ToLowerInvariant().Replace("my apps", "apps"));
        else
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(a) { UseShellExecute = true }); }
            catch (Exception ex) { say("Could not open: " + ex.Message); }
        }
        return true;
    }
}

// The bottom-centre chip that shows what you are typing after #, and short messages.
public class CodeChip : Border
{
    readonly TextBlock t = Ui.Text("", 20, true);
    public CodeChip()
    {
        HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Bottom;
        Margin = new Thickness(0, 0, 0, 120); Padding = new Thickness(22, 10); CornerRadius = new CornerRadius(22);
        Background = Ui.B("#EE0B182A"); BorderBrush = Ui.B("#8869B8FF"); BorderThickness = new Thickness(2);
        IsHitTestVisible = false; IsVisible = false; Child = t;
    }
    public void Show(string text) { t.Text = text; IsVisible = true; }
    public void Hide() => IsVisible = false;
    public void Flash(string text, int ms = 2500)
    {
        Show(text);
        Avalonia.Threading.DispatcherTimer.RunOnce(() => { if (t.Text == text) Hide(); }, TimeSpan.FromMilliseconds(ms));
    }
}

// The list of shortcut words.
public class CodesView : Grid, IKeyHandler, ITopAware
{
    readonly Action back;
    public CodesView(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new StackPanel { Margin = new Thickness(64, 26, 64, 70), Spacing = 8 };
        page.Children.Add(GameRowStyle.Header(s.ShellMode, null));
        var title = Ui.Text("Shortcut words", 30, true); title.Margin = new Thickness(0, 22, 0, 0);
        page.Children.Add(title);
        page.Children.Add(Ui.Text("Type # and a word anywhere in Mega Hub +, then press Enter.", 15, false, "#AAFFFFFF"));
        var list = new StackPanel { Spacing = 8, Margin = new Thickness(0, 14, 0, 0) };
        foreach (var c in Codes.BuiltIn) list.Children.Add(Row("#" + c.Code, c.Note));
        foreach (var c in s.CustomCodes) list.Children.Add(Row("#" + c.Code, string.IsNullOrWhiteSpace(c.Note) ? c.Action : c.Note));
        page.Children.Add(new ScrollViewer { Content = list, MaxHeight = 420 });
        Children.Add(page);
        hints.Set(("B", "Esc", "Back"));
    }
    static Border Row(string a, string b)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18 };
        var x = Ui.Text(a, 18, true, "#69B8FF"); x.Width = 150;
        sp.Children.Add(x); sp.Children.Add(Ui.Text(b, 16, false, "#E6FFFFFF"));
        return new Border { Padding = new Thickness(16, 12), CornerRadius = new CornerRadius(12), Background = Ui.B("#CC101C30"), Child = sp };
    }
    public bool AtTop => true;
    public void OnKey(Key key) { if (key == Key.Escape || key == Key.Back) back(); }
}
