using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// First-time setup: one question per screen, big cards, step dots on top.
public class SetupView : Grid, IKeyHandler
{
    record Card(string Title, string Sub, string[] Bullets, string? Note, bool Current, string Icon, double Ratio = 0);
    record Step(string Title, string Line, string Later, List<Card> Cards, Action<int> Apply, bool Small = false, bool Multi = false);

    readonly AppSettings s;
    readonly Action applyMode;
    readonly Action done;
    readonly HintBar hints;
    readonly List<Step> steps = new();
    int step, sel;
    bool wantShell, wantPictures;
    readonly Action? openAddons;
    const string Icons = "Segoe Fluent Icons, Segoe MDL2 Assets";

    public SetupView(AppSettings s, Action applyMode, Action done, HintBar hints, Action? openAddons = null)
    {
        this.openAddons = openAddons;
        this.s = s; this.applyMode = applyMode; this.done = done; this.hints = hints;
        wantShell = s.ShellMode;
        Background = Ui.Grad("#0A1220", "#0E1A33");   // calm dark blue like the rest of the app

        steps.Add(new("Welcome!", "Your PC as a console. A few questions, then you're ready.", "Settings › Startup & Modes",
            new() { new("English", "Interface in English", Array.Empty<string>(), null, true, "") },
            _ => { }));

        var shapes = new (TileShape v, string name, string sub, double ratio)[]
        {
            (TileShape.Short, "Box cover", "3:4", 3.0 / 4), (TileShape.Poster, "Steam poster", "2:3", 2.0 / 3), (TileShape.Square, "Square", "1:1", 1),
            (TileShape.Retro, "Retro wide", "4:3", 4.0 / 3), (TileShape.Slim, "Slim poster", "9:16", 9.0 / 16), (TileShape.Wide, "Widescreen", "16:9", 16.0 / 9),
            (TileShape.Original, "Original shape", "Each cover as it is", 2.0 / 3),
        };
        steps.Add(new("How should your games look?", "Pick the shape of the game covers.", "Settings › Appearance › Tile shape",
            shapes.Select(x => new Card(x.name, x.sub, Array.Empty<string>(), null, s.Shape == x.v, "")).ToList(),
            i => { s.Shape = shapes[i].v; }, true));

        steps.Add(new("What should happen when this PC starts?", "You can change this any time in Settings.", "Settings › Startup & Modes",
            new()
            {
                new("Normal Windows", "I open Mega Hub + myself", new[] { "Windows starts as it always does", "Steam & co. stay untouched" }, null, !s.ShellMode, ""),
                new("Ask me", "Mega Hub mode or PC mode", new[] { "Mega Hub + opens after you sign in", "You choose Mega Hub mode or PC mode each time", "Back to Windows any time (Ctrl+Alt+Q)" }, "Takes effect the next time you sign in.", s.ShellMode, ""),
            },
            i => { wantShell = i == 1; }));

        steps.Add(new("Where are your games?", "Tick the stores to look in. Press A on a card to switch it.", "Settings › Games",
            new()
            {
                new("Steam", "Installed Steam games", Array.Empty<string>(), null, s.UseSteam, ""),
                new("Epic Games", "Installed Epic games", Array.Empty<string>(), null, s.UseEpic, ""),
                new("GOG", "Installed GOG games", Array.Empty<string>(), null, s.UseGog, ""),
                new("Continue", "Add your own folders later in Settings › Games", Array.Empty<string>(), null, false, ""),
            },
            _ => { }, true, true));

        steps.Add(new("White box in Windows?", "When you use the pad as a mouse, Windows can draw a white box around buttons in its own Settings.", "Settings › Controller",
            new()
            {
                new("Leave it", "Windows as it is", new[] { "Nothing is changed" }, null, true, ""),
                new("Turn it off", "Recommended if it bothers you", new[] { "Changes one Windows value, so Windows stops using the pad as arrow keys", "Needs one Windows admin prompt", "May not work on every Windows version", "Undo any time in Settings › Controller, and it is undone automatically if you uninstall Mega Hub +" }, null, false, ""),
            },
            i => { if (i == 1) _ = Task.Run(() => GamepadBorder.Set(true)); }));

        steps.Add(new("Guide button menu", "The Guide / PS button opens the Mega Hub + bar from any game. Two other programs may take that button first.", "Windows and Steam settings",
            new()
            {
                new("Windows Game Bar", "Turn it off", new[] { "Open Windows Settings › Gaming › Game Bar", "Turn OFF: Allow your controller to open Game Bar", "Otherwise Windows grabs the button first" }, null, false, ""),
                new("Steam", "Turn it off", new[] { "Open Steam › Settings › Controller", "Turn OFF: Guide Button Focuses Steam", "Otherwise Steam grabs the button first" }, null, false, ""),
                new("Always works", "No settings needed", new[] { "Hold LB + RB + Start for 1 second", "Opens the same Mega Hub + bar", "Use it if the Guide button does nothing" }, "Press A to continue.", false, ""),
            },
            _ => { }));

        steps.Add(new("Game info and pictures", "Wide pictures, descriptions and trailers for your games. Pick where they come from.", "Settings › Accounts & Add-ons",
            new()
            {
                new("Free built-in service", "No sign-up", new[] { "Works right away, nothing to set up", "Shared by everyone, so it can be slow or limited", "If it ever pauses, only the pictures and descriptions are affected, never your games" }, null, true, ""),
                new("My own free key", "Recommended", new[] { "Best choice: a free key from dev.twitch.tv (takes about 2 minutes)", "You paste it once; nothing is shared with anyone", "Saved only on this PC, and only your own key is used", "Faster and more reliable than the shared service" }, "Opens Accounts & Add-ons when setup ends. The free service is never used while your own key is on.", false, ""),
            },
            i => { wantPictures = i == 1; }));

        step = 0;
        Render();
    }

    void Render()
    {
        Children.Clear();
        RowDefinitions.Clear();
        ColumnDefinitions.Clear();
        var st = steps[step];
        if (sel >= st.Cards.Count) sel = 0;

        var col = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(40, 50, 40, 120) };

        // step dots
        var dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 22) };
        for (int i = 0; i < steps.Count; i++)
            dots.Children.Add(new Border
            {
                Width = i == step ? 34 : 10, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(4, 0),
                Background = Ui.B(i == step ? "#79BDFF" : i < step ? "#3F6FA8" : "#2B3A52"),
            });
        col.Children.Add(dots);

        if (step == 0)
        {
            var brand = Ui.Text("Mega Hub +", 44, true);
            brand.HorizontalAlignment = HorizontalAlignment.Center;
            col.Children.Add(brand);
        }
        var title = Ui.Text(st.Title, step == 0 ? 28 : 34, true);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Margin = new Thickness(0, 6, 0, 4);
        col.Children.Add(title);
        var line = Ui.Text(st.Line, 19, false, "#9FB6DA");
        line.HorizontalAlignment = HorizontalAlignment.Center;
        line.Margin = new Thickness(0, 0, 0, 30);
        col.Children.Add(line);

        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 1240 };
        for (int i = 0; i < st.Cards.Count; i++) row.Children.Add(MakeCard(st, i));
        col.Children.Add(row);

        var later = Ui.Text("Change it later: " + st.Later, 16, false, "#8FA3BD");
        later.HorizontalAlignment = HorizontalAlignment.Center;
        later.Margin = new Thickness(0, 34, 0, 0);
        col.Children.Add(later);
        Children.Add(new ScrollViewer { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = col });

        var tag = Ui.Text("Mega Hub setup   ·   Step " + (step + 1) + " of " + steps.Count, 16, false, "#8FA3BD");
        tag.HorizontalAlignment = HorizontalAlignment.Left; tag.VerticalAlignment = VerticalAlignment.Top; tag.Margin = new Thickness(40, 34, 0, 0);
        Children.Add(tag);

        var clock = Ui.Clock(); clock.FontSize = 22;
        clock.HorizontalAlignment = HorizontalAlignment.Right; clock.VerticalAlignment = VerticalAlignment.Top;
        clock.Margin = new Thickness(0, 28, 40, 0);
        Children.Add(clock);

        if (step == 0) hints.Set(("A", "Enter", "Choose"), ("Y", "Y", "Later"), ("≡", "S", "Exit setup"));
        else hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Back"), ("Y", "Y", "Later"), ("≡", "S", "Exit setup"));
    }

    Control MakeCard(Step st, int i)
    {
        var c = st.Cards[i];
        bool on = i == sel;
        double w = st.Small ? 250 : 360;
        var inner = new StackPanel();
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(new TextBlock { Text = c.Icon, FontFamily = new FontFamily(Icons), FontSize = 26, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left });
        if (c.Current)
        {
            var badge = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 2), Child = Ui.Text("Current", 14, true, "#0A1220") };
            Grid.SetColumn(badge, 1);
            top.Children.Add(badge);
        }
        inner.Children.Add(top);
        if (c.Ratio > 0)
        {
            // a real-proportion preview of the shape (width x height follows the ratio)
            double ph = Math.Min(130, 200 / c.Ratio), pw = ph * c.Ratio;
            inner.Children.Add(new Border
            {
                Width = pw, Height = ph, Margin = new Thickness(0, 12, 0, 4), HorizontalAlignment = HorizontalAlignment.Center,
                CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(2),
                BorderBrush = Brushes.White, Background = Ui.B(on ? "#55FFFFFF" : "#33FFFFFF"),
                Child = Ui.Text(c.Sub.Length <= 5 ? c.Sub : "?", 15, true),
                BoxShadow = BoxShadows.Parse("0 0 0 0 #00000000"),
            });
            ((Border)inner.Children[^1]).Child!.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        }
        var name = Ui.Text(c.Title, st.Small ? 26 : 32, true);
        name.Margin = new Thickness(0, 14, 0, 2);
        name.TextWrapping = TextWrapping.Wrap;
        inner.Children.Add(name);
        inner.Children.Add(Ui.Text(st.Small ? c.Sub : c.Sub, 16, false, on ? "#FFFFFF" : "#9FB6DA"));
        foreach (var b in c.Bullets)
        {
            var bl = Ui.Text("•  " + b, 17, false, "#CFD8E6");
            bl.TextWrapping = TextWrapping.Wrap;
            bl.Margin = new Thickness(0, 8, 0, 0);
            inner.Children.Add(bl);
        }
        if (c.Note != null)
        {
            var n = Ui.Text(c.Note, 15, false, "#9FB6DA");
            n.TextWrapping = TextWrapping.Wrap;
            n.Margin = new Thickness(0, 14, 0, 0);
            inner.Children.Add(n);
        }
        var card = new Border
        {
            Width = w, MinHeight = st.Small ? 200 : 230, Margin = new Thickness(10), Padding = new Thickness(22, 18),
            CornerRadius = new CornerRadius(14),
            Background = Ui.B(on ? "#13203A" : "#101A2D"),
            BorderBrush = Ui.B(on ? "#79BDFF" : "#2B3A52"),
            BorderThickness = new Thickness(on ? 2 : 1),
            Child = inner,
        };
        if (on) card.BoxShadow = BoxShadows.Parse("0 0 24 3 #6679BDFF");
        card.PointerPressed += (_, _) => { sel = i; Choose(); };
        return card;
    }

    void Choose()
    {
        if (steps[step].Multi)
        {
            var cards = steps[step].Cards;
            if (sel < cards.Count - 1) { cards[sel] = cards[sel] with { Current = !cards[sel].Current }; Render(); return; }
            s.UseSteam = cards[0].Current; s.UseEpic = cards[1].Current; s.UseGog = cards[2].Current;
            GameLibrary.Reload();
        }
        steps[step].Apply(sel);
        s.Save();
        if (step < steps.Count - 1) { step++; sel = CurrentIndex(steps[step]); Render(); }
        else Finish();
    }

    static int CurrentIndex(Step st) { var i = st.Cards.FindIndex(c => c.Current); return i < 0 ? 0 : i; }

    void Finish()
    {
        if (wantShell != s.ShellMode)
        {
            if (wantShell) { if (ShellControl.Enable()) s.ShellMode = true; }
            else { ShellControl.Disable(); s.ShellMode = false; }
        }
        s.SetupDone = true;
        s.Save();
        applyMode();
        if (wantPictures && openAddons != null) openAddons(); else done();
    }

    void Exit() { s.SetupDone = true; s.Save(); done(); }

    public void OnKey(Key key)
    {
        var st = steps[step];
        if (key == Key.Left && sel > 0) { sel--; Render(); }
        else if (key == Key.Right && sel < st.Cards.Count - 1) { sel++; Render(); }
        else if (key == Key.Up && st.Small && sel >= 4) { sel -= 4; Render(); }
        else if (key == Key.Down && st.Small && sel + 4 < st.Cards.Count) { sel += 4; Render(); }
        else if (key == Key.Enter || key == Key.Space) Choose();
        else if (key == Key.Escape && step > 0) { step--; sel = CurrentIndex(steps[step]); Render(); }
        else if (key == Key.Y)   // Later: skip this question
        {
            if (step < steps.Count - 1) { step++; sel = CurrentIndex(steps[step]); Render(); }
            else Finish();
        }
        else if (key == Key.S) Exit();
    }
}
