using System.Net.Http;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Developer options only: the newest GitHub build as a loading screen (running / green / red, how long it takes), read from GitHub's public build list.
public class BuildsView : Grid, IKeyHandler, ITopAware
{
    const string Repo = "jjrussellite28-art/Mega-hub-";
    static readonly HttpClient http = MakeHttp();
    static HttpClient MakeHttp() { var h = new HttpClient { Timeout = TimeSpan.FromSeconds(15) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus"); return h; }

    record Run(string Msg, string Status, string Conclusion, DateTime Start, DateTime Updated);

    readonly Action back;
    readonly StackPanel body = new() { Spacing = 14 };
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(8) };
    List<Run> runs = new();
    string error = "Loading...";

    public BuildsView(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new StackPanel { Margin = new Thickness(64, 26, 64, 70), Spacing = 8 };
        page.Children.Add(GameRowStyle.Header(s.ShellMode, null));
        var title = Ui.Text("Builds", 34, true); title.Margin = new Thickness(0, 22, 0, 0);
        page.Children.Add(title);
        page.Children.Add(Ui.Text("Developer only. The newest build on GitHub, refreshed every few seconds.", 17, false, "#B9CDEA"));
        page.Children.Add(body);
        Children.Add(page);
        hints.Set(("B", "Esc", "Back"));
        AttachedToVisualTree += (_, _) => { timer.Tick += (_, _) => _ = Load(); timer.Start(); _ = Load(); };
        DetachedFromVisualTree += (_, _) => timer.Stop();
        Paint();
    }

    async Task Load()
    {
        try
        {
            var json = await http.GetStringAsync("https://api.github.com/repos/" + Repo + "/actions/runs?per_page=8");
            using var d = JsonDocument.Parse(json);
            var l = new List<Run>();
            foreach (var r in d.RootElement.GetProperty("workflow_runs").EnumerateArray())
            {
                var msg = r.TryGetProperty("head_commit", out var hc) && hc.ValueKind == JsonValueKind.Object ? (hc.GetProperty("message").GetString() ?? "").Split('\n')[0] : "";
                var st = r.GetProperty("status").GetString() ?? "";
                var cc = r.TryGetProperty("conclusion", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() ?? "" : "";
                var start = r.GetProperty("run_started_at").GetDateTime().ToLocalTime();
                var upd = r.GetProperty("updated_at").GetDateTime().ToLocalTime();
                l.Add(new Run(msg, st, cc, start, upd));
            }
            runs = l; error = "";
        }
        catch (Exception ex) { error = "Could not read GitHub right now (" + ex.Message + ")"; }
        Dispatcher.UIThread.Post(Paint);
    }

    static string Dur(TimeSpan t) => t.TotalMinutes >= 1 ? (int)t.TotalMinutes + " min " + t.Seconds + " s" : t.Seconds + " s";

    void Paint()
    {
        body.Children.Clear();
        if (runs.Count == 0) { body.Children.Add(Ui.Text(error, 20, false, "#B9CDEA")); return; }
        var cur = runs[0];
        bool running = cur.Status != "completed";
        var done = runs.Where(r => r.Status == "completed" && r.Conclusion == "success").Select(r => (r.Updated - r.Start).TotalSeconds).Where(x => x > 20).ToList();
        double avg = done.Count > 0 ? done.Average() : 180;
        double elapsed = ((running ? DateTime.Now : cur.Updated) - cur.Start).TotalSeconds;
        double pct = running ? Math.Min(0.95, elapsed / avg) : 1;
        string colour = running ? "#69B8FF" : cur.Conclusion == "success" ? "#3DDC84" : "#FF4D5E";
        string word = running ? (cur.Status == "queued" ? "Waiting to start" : "Building...") : cur.Conclusion == "success" ? "Build is green" : "Build FAILED (" + cur.Conclusion + ")";
        var card = new StackPanel { Spacing = 10 };
        card.Children.Add(Ui.Text(word, 30, true, colour));
        card.Children.Add(Ui.Text(cur.Msg, 18, false, "#E6FFFFFF"));
        var track = new Border { Height = 18, CornerRadius = new CornerRadius(9), Background = Ui.B("#1B2A47"), Width = 820, HorizontalAlignment = HorizontalAlignment.Left };
        track.Child = new Border { Height = 18, CornerRadius = new CornerRadius(9), Background = Ui.B(colour), Width = 820 * pct, HorizontalAlignment = HorizontalAlignment.Left };
        card.Children.Add(track);
        card.Children.Add(Ui.Text(running ? "Running for " + Dur(TimeSpan.FromSeconds(elapsed)) + "  ·  usually about " + Dur(TimeSpan.FromSeconds(avg)) + (elapsed > avg ? "  ·  taking longer than usual" : "")
            : "Took " + Dur(TimeSpan.FromSeconds(elapsed)) + "  ·  finished " + cur.Updated.ToString("h:mm tt"), 17, false, "#B9CDEA"));
        body.Children.Add(new Border { Padding = new Thickness(26, 20), CornerRadius = new CornerRadius(18), Background = Ui.B("#CC0C1C3A"), BorderBrush = Ui.B(colour), BorderThickness = new Thickness(2), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left, Child = card });
        var hist = new StackPanel { Spacing = 4 };
        hist.Children.Add(Ui.Text("Recent builds", 18, true, "#69B8FF"));
        foreach (var r in runs.Skip(1).Take(5))
        {
            bool ok = r.Conclusion == "success"; bool run = r.Status != "completed";
            hist.Children.Add(Ui.Text((run ? "\u25CF " : ok ? "\u2714 " : "\u2716 ") + r.Msg + "  ·  " + (run ? "running" : Dur(r.Updated - r.Start)), 16, false, run ? "#69B8FF" : ok ? "#3DDC84" : "#FF4D5E"));
        }
        body.Children.Add(hist);
    }

    public bool AtTop => true;
    public void OnKey(Key key) { if (key == Key.Escape || key == Key.Back) back(); }
}
