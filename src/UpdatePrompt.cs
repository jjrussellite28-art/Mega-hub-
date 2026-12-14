using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// A dimmed screen over whatever you are on: "New version available" with the main new things.
public class UpdatePrompt : Grid, IKeyHandler
{
    readonly Action update, keep;
    readonly Border updateBtn, keepBtn;
    readonly TextBlock status;
    int sel;       // 0 = Update now, 1 = Keep this version
    bool busy;

    public UpdatePrompt(Updater.Info info, Action update, Action keep)
    {
        this.update = update; this.keep = keep;
        Background = Ui.B("#C8000000");
        var card = new Border
        {
            Background = Ui.B("#10223F"), BorderBrush = Ui.B("#3D6FB8"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(20),
            Padding = new Thickness(36, 30), MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            BoxShadow = BoxShadows.Parse("0 0 40 6 #553D6FB8"),
        };
        var col = new StackPanel { Spacing = 10 };
        col.Children.Add(Ui.Text("New version available", 34, true));
        col.Children.Add(Ui.Text("You have " + BuildInfo.Version + ". Version " + info.Version + " is ready.", 18, false, "#9FB6DA"));
        if (info.Notes.Count > 0)
        {
            var h = Ui.Text("What's new", 20, true, "#CFE0FF"); h.Margin = new Thickness(0, 12, 0, 0); col.Children.Add(h);
            foreach (var n in info.Notes) { var t = Ui.Text("•  " + n, 18, false, "#CFE0FF"); t.TextWrapping = TextWrapping.Wrap; col.Children.Add(t); }
        }
        status = Ui.Text("", 16, false, "#FFD28A"); status.TextWrapping = TextWrapping.Wrap; col.Children.Add(status);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(0, 18, 0, 0) };
        updateBtn = Btn("Update now"); keepBtn = Btn("Keep this version");
        updateBtn.PointerPressed += (_, e) => { sel = 0; Go(); e.Handled = true; };
        keepBtn.PointerPressed += (_, e) => { if (!busy) keep(); e.Handled = true; };
        row.Children.Add(updateBtn); row.Children.Add(keepBtn);
        col.Children.Add(row);
        col.Children.Add(Ui.Text("A  Select      B  Keep this version", 15, false, "#7F97BC"));
        card.Child = col;
        Children.Add(card);
        Paint();
    }

    static Border Btn(string text) => new()
    {
        CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(3), Padding = new Thickness(26, 12), Cursor = new Cursor(StandardCursorType.Hand),
        Child = Ui.Text(text, 22, true),
    };

    void Paint()
    {
        updateBtn.Background = Ui.B(sel == 0 ? "#2F9E44" : "#1F6B2E"); updateBtn.BorderBrush = sel == 0 ? Brushes.White : Brushes.Transparent;
        keepBtn.Background = Ui.B(sel == 1 ? "#34508A" : "#243A63"); keepBtn.BorderBrush = sel == 1 ? Brushes.White : Brushes.Transparent;
    }

    public void Say(string t) => status.Text = t;
    public void Fail(string t) { busy = false; status.Text = t; }

    void Go()
    {
        if (busy) return;
        busy = true; status.Text = "Downloading the update...";
        update();
    }

    public void OnKey(Key key)
    {
        if (busy) return;
        if (key == Key.Left || key == Key.Up) sel = 0;
        else if (key == Key.Right || key == Key.Down) sel = 1;
        else if (key == Key.Enter || key == Key.Space) { if (sel == 0) Go(); else keep(); return; }
        else if (key == Key.Escape || key == Key.Back) { keep(); return; }
        else return;
        Paint();
    }
}
