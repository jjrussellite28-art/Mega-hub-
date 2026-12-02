using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Game Stream, step one: install Sunshine (the host program) from its official GitHub page, set its username and password,
// and check that it is running. Other devices then connect with the normal Moonlight app.
// Sunshine: github.com/LizardByte/Sunshine (GPL-3). Moonlight: moonlight-stream.org (GPL-3).
public class StreamView : Grid, IKeyHandler, ITopAware
{
    record Item(string Label, string Value, Action Act);
    readonly Action back;
    readonly StackPanel list = new();
    readonly TextBlock status = Ui.Text("", 16, true, "#F5C542");
    readonly StackPanel host = new();
    List<Item> items = new();
    int sel;
    bool busy, confirmDownload;
    string? user;            // while setting the login: the user name is typed first
    string stateLine = "Looking...";
    TextBox? box; OskPanel? osk; string? asking;

    static readonly HttpClient gh = Make(false);
    static readonly HttpClient local = Make(true);
    static HttpClient Make(bool anyCert)
    {
        var h = new HttpClientHandler();
        if (anyCert) h.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;   // only ever used for this PC's own Sunshine (self-signed)
        var c = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(8) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus");
        return c;
    }

    static string? SunshineExe()
    {
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
        {
            var p = Path.Combine(root, "Sunshine", "sunshine.exe");
            if (File.Exists(p)) return p;
        }
        return null;
    }

    public bool AtTop => asking == null && sel == 0;

    public StreamView(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text("Game Stream", 30, true); title.Margin = new Thickness(0, 22, 0, 4);
        var sub = Ui.Text("Play your PC from a phone, tablet or another PC. This PC runs Sunshine; the other device runs the free Moonlight app.", 15, false, "#AAFFFFFF");
        sub.TextWrapping = TextWrapping.Wrap; sub.MaxWidth = 900;
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);
        host.Children.Add(list);
        var scroll = new ScrollViewer { Margin = new Thickness(0, 18, 0, 0), Content = host };
        Grid.SetRow(scroll, 2); page.Children.Add(scroll);
        status.TextWrapping = TextWrapping.Wrap;
        Grid.SetRow(status, 3); page.Children.Add(status);
        Children.Add(page);
        hints.Set(("A", "Enter", "Choose"), ("B", "Esc", "Back"));
        _ = Refresh();
    }

    void Say(string m) => Dispatcher.UIThread.Post(() => status.Text = m);

    async Task<bool> WebUp()
    {
        try { var r = await local.GetAsync("https://localhost:47990/api/configLocale"); return r.IsSuccessStatusCode; } catch { return false; }
    }

    async Task Refresh()
    {
        var exe = SunshineExe();
        bool up = exe != null && await WebUp();
        var list2 = new List<Item>();
        if (exe == null)
        {
            stateLine = "Sunshine is not installed on this PC.";
            if (!confirmDownload) list2.Add(new("Install Sunshine", "Downloads the official installer", () => { confirmDownload = true; _ = Refresh(); }));
            else
            {
                list2.Add(new("Yes, download it", "From github.com/LizardByte/Sunshine (about 30 MB)", () => { confirmDownload = false; _ = Install(); }));
                list2.Add(new("Cancel", "", () => { confirmDownload = false; _ = Refresh(); }));
            }
        }
        else
        {
            stateLine = up ? "Sunshine is installed and running." : "Sunshine is installed but not answering yet. Give it a few seconds, then check again.";
            list2.Add(new("Set username and password", "The login for Sunshine's settings", () => Ask("user")));
            list2.Add(new("Check again", "Is Sunshine running?", () => { _ = Refresh(); }));
            list2.Add(new("Open Sunshine's web page", "Only if the login above did not work", () => { try { Process.Start(new ProcessStartInfo("https://localhost:47990") { UseShellExecute = true }); } catch { } }));
        }
        items = list2; sel = Math.Clamp(sel, 0, Math.Max(0, items.Count - 1));
        Dispatcher.UIThread.Post(() => { if (!busy) status.Text = stateLine; Paint(); });
    }

    async Task Install()
    {
        if (busy) return;
        busy = true;
        try
        {
            Say("Looking up the latest Sunshine...");
            var json = await gh.GetStringAsync("https://api.github.com/repos/LizardByte/Sunshine/releases/latest");
            using var d = JsonDocument.Parse(json);
            var want = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "Sunshine-Windows-ARM64-installer.msi" : "Sunshine-Windows-AMD64-installer.msi";
            string? url = null;
            foreach (var a in d.RootElement.GetProperty("assets").EnumerateArray())
                if (a.GetProperty("name").GetString() == want) url = a.GetProperty("browser_download_url").GetString();
            if (url == null || !url.StartsWith("https://github.com/LizardByte/Sunshine/", StringComparison.Ordinal)) { Say("Could not find the Windows installer on Sunshine's release page."); busy = false; return; }
            var file = Path.Combine(Path.GetTempPath(), "MegaHubPlus-Sunshine.msi");
            using (var dl = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
            {
                dl.DefaultRequestHeaders.UserAgent.ParseAdd("MegaHubPlus");
                using var resp = await dl.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                resp.EnsureSuccessStatusCode();
                var total = resp.Content.Headers.ContentLength ?? 0;
                using var src = await resp.Content.ReadAsStreamAsync();
                using var dst = File.Create(file);
                var buf = new byte[81920]; long got = 0; int n; var last = DateTime.UtcNow;
                while ((n = await src.ReadAsync(buf)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n)); got += n;
                    if (DateTime.UtcNow - last > TimeSpan.FromMilliseconds(400)) { last = DateTime.UtcNow; Say("Downloading Sunshine... " + (total > 0 ? (int)(100 * got / total) + "%" : (got / 1048576) + " MB")); }
                }
            }
            Say("Opening the Windows installer. It asks for permission: answer Yes (this may need your mouse or keyboard once). Come back here when it finishes.");
            Process.Start(new ProcessStartInfo("msiexec.exe", "/i \"" + file + "\"") { UseShellExecute = true });
        }
        catch (Exception e) { AppLog.Write("sunshine install: " + e.Message); Say("Could not download Sunshine: " + e.Message); }
        busy = false;
        await Task.Delay(3000);
        await Refresh();
    }

    void Ask(string what)
    {
        asking = what;
        box = new TextBox { Watermark = what == "user" ? "New user name, then Done" : "New password, then Done", FontSize = 17, Margin = new Thickness(0, 12, 0, 0), MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left, PasswordChar = what == "user" ? '\0' : '•' };
        Action commit = () => { var t = box?.Text?.Trim() ?? ""; End(); if (t.Length == 0) return; if (what == "user") { user = t; Ask("pass"); } else _ = SaveLogin(user ?? "", t); };
        Action cancel = () => End();
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; commit(); } else if (e.Key == Key.Escape) { e.Handled = true; cancel(); } };
        osk = new OskPanel(box, commit, cancel);
        host.Children.Add(box); host.Children.Add(osk);
        Dispatcher.UIThread.Post(() => box.Focus());
    }

    void End()
    {
        asking = null;
        if (box != null) host.Children.Remove(box);
        if (osk != null) host.Children.Remove(osk);
        box = null; osk = null;
    }

    async Task SaveLogin(string u, string p)
    {
        var exe = SunshineExe(); if (exe == null) return;
        Say("Saving the login...");
        var msg = await Task.Run(() =>
        {
            try
            {
                var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                psi.ArgumentList.Add("--creds"); psi.ArgumentList.Add(u); psi.ArgumentList.Add(p);
                using var pr = Process.Start(psi)!;
                if (!pr.WaitForExit(15000)) { try { pr.Kill(); } catch { } return "Sunshine did not answer. Try \"Open Sunshine's web page\" and make the login there once."; }
                return pr.ExitCode == 0 ? "Login saved. Use it when Sunshine's settings ask (next step: settings in Mega Hub +)." : "Sunshine did not accept that. Try \"Open Sunshine's web page\" and make the login there once.";
            }
            catch (Exception e) { return "Could not run Sunshine: " + e.Message; }
        });
        user = null; Say(msg);
    }

    void Paint()
    {
        list.Children.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i]; bool on = i == sel && asking == null; int idx = i;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            g.Children.Add(Ui.Text(it.Label, 19, true));
            var v = Ui.Text(it.Value, 15, false, "#B9CDEA"); v.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(v, 1); g.Children.Add(v);
            var b = new Border { Padding = new Thickness(22, 15), Margin = new Thickness(0, 0, 0, 8), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left, Child = g,
                Background = Ui.B(on ? "#552A4A86" : "#E614233F"), BorderBrush = Ui.B(on ? "#69B8FF" : "#2A3B5C") };
            b.PointerPressed += (_, e) => { sel = idx; Paint(); it.Act(); e.Handled = true; };
            list.Children.Add(b);
        }
    }

    public void OnKey(Key key)
    {
        if (asking != null) { osk?.OnKey(key); return; }
        if (key == Key.Escape || key == Key.Back) { if (confirmDownload) { confirmDownload = false; _ = Refresh(); } else back(); return; }
        if (items.Count == 0) return;
        if (key == Key.Down && sel < items.Count - 1) sel++;
        else if (key == Key.Up && sel > 0) sel--;
        else if (key == Key.Enter || key == Key.Space) { items[sel].Act(); return; }
        else return;
        Paint();
    }
}
