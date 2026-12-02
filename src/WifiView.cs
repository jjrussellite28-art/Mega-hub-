using System.Diagnostics;
using System.Security;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MegaHubPlus;

// Wi-Fi inside Mega Hub +: list the networks, connect to saved ones, type a password with the on-screen keyboard for new ones.
// Uses Windows' own netsh tool (works with English Windows; other languages may show an empty list). Bluetooth stays in Windows Settings.
public class WifiView : Grid, IKeyHandler, ITopAware
{
    record Net(string Name, string Auth, int Signal, bool Known, bool Connected);
    readonly AppSettings st;
    readonly Action back;
    readonly StackPanel list = new();
    readonly TextBlock status = Ui.Text("Looking for networks...", 16, true, "#F5C542");
    readonly ScrollViewer scroller;
    readonly StackPanel host = new();
    List<Net> nets = new();
    int sel;
    bool busy;
    string? asking;          // network name while typing a password
    TextBox? box; OskPanel? osk;

    public bool AtTop => sel == 0 && asking == null;

    public WifiView(AppSettings s, Action back, HintBar hints)
    {
        st = s; this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(64, 26, 64, 70) };
        var clock = Ui.Clock(); clock.FontSize = 20;
        page.Children.Add(GameRowStyle.Header(s.ShellMode, clock));
        var title = Ui.Text("Wi-Fi", 30, true); title.Margin = new Thickness(0, 22, 0, 4);
        var sub = Ui.Text("A connects. New networks ask for the password. X looks again.", 15, false, "#AAFFFFFF");
        var head = new StackPanel(); head.Children.Add(title); head.Children.Add(sub);
        Grid.SetRow(head, 1); page.Children.Add(head);
        host.Children.Add(list);
        scroller = new ScrollViewer { Margin = new Thickness(0, 18, 0, 0), Content = host };
        Grid.SetRow(scroller, 2); page.Children.Add(scroller);
        status.TextWrapping = TextWrapping.Wrap;
        Grid.SetRow(status, 3); page.Children.Add(status);
        Children.Add(page);
        hints.Set(("A", "Enter", "Connect"), ("X", "X", "Look again"), ("B", "Esc", "Back"));
        _ = Refresh();
    }

    static string Run(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("netsh", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using var p = Process.Start(psi)!;
            var o = p.StandardOutput.ReadToEnd();
            p.WaitForExit(10000);
            return o;
        }
        catch (Exception e) { AppLog.Write("netsh: " + e.Message); return ""; }
    }

    async Task Refresh()
    {
        if (busy) return;
        busy = true; Say("Looking for networks...");
        var found = await Task.Run(() =>
        {
            var res = new List<Net>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in Run("wlan show profiles").Split('\n'))
            {
                var i = l.IndexOf(':'); if (i > 0 && l.Contains("All User Profile", StringComparison.OrdinalIgnoreCase)) known.Add(l.Substring(i + 1).Trim());
            }
            string connected = "";
            foreach (var l in Run("wlan show interfaces").Split('\n'))
            {
                var t = l.Trim();
                if (t.StartsWith("SSID", StringComparison.OrdinalIgnoreCase) && !t.StartsWith("SSID name", StringComparison.OrdinalIgnoreCase) && !t.StartsWith("BSSID", StringComparison.OrdinalIgnoreCase)) { var i = t.IndexOf(':'); if (i > 0) connected = t.Substring(i + 1).Trim(); }
            }
            string name = "", auth = ""; int sig = 0; bool have = false;
            void Flush() { if (have && name.Length > 0 && !res.Any(r => r.Name == name)) res.Add(new Net(name, auth, sig, known.Contains(name), name == connected)); have = false; name = ""; auth = ""; sig = 0; }
            foreach (var l in Run("wlan show networks mode=bssid").Split('\n'))
            {
                var t = l.Trim(); var i = t.IndexOf(':'); if (i < 0) continue;
                var key = t.Substring(0, i).Trim(); var val = t.Substring(i + 1).Trim();
                if (key.StartsWith("SSID ") && !key.StartsWith("SSID name")) { Flush(); name = val; have = true; }
                else if (key == "Authentication") auth = val;
                else if (key == "Signal") { int.TryParse(val.TrimEnd('%'), out var v); sig = Math.Max(sig, v); }
            }
            Flush();
            return res.OrderByDescending(r => r.Connected).ThenByDescending(r => r.Signal).ToList();
        });
        nets = found; busy = false;
        sel = Math.Clamp(sel, 0, Math.Max(0, nets.Count - 1));
        Say(nets.Count == 0 ? "No networks found. Is Wi-Fi switched on? (This needs Windows in English.)" : nets.Count + " networks found.");
        Paint();
    }

    void Say(string m) => Dispatcher.UIThread.Post(() => status.Text = m);

    void Paint()
    {
        list.Children.Clear();
        for (int i = 0; i < nets.Count; i++)
        {
            var n = nets[i]; bool on = i == sel && asking == null; int idx = i;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
            g.Children.Add(Ui.Text(n.Name, 18, n.Connected));
            var tag = Ui.Text(n.Connected ? "Connected" : n.Known ? "Saved" : n.Auth.Contains("Open", StringComparison.OrdinalIgnoreCase) ? "Open" : "Password", 15, false, n.Connected ? "#7CE08A" : "#CCFFFFFF");
            tag.Margin = new Thickness(12, 0, 12, 0); Grid.SetColumn(tag, 1); g.Children.Add(tag);
            var sg = Ui.Text(n.Signal + "%", 15, false, "#99FFFFFF"); Grid.SetColumn(sg, 2); g.Children.Add(sg);
            var b = new Border { Padding = new Thickness(20, 12), Margin = new Thickness(0, 0, 0, 8), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left, Child = g,
                Background = Ui.B(on ? "#F01B3350" : "#CC101C30"), BorderBrush = Ui.B(on ? "#69B8FF" : "#33FFFFFF") };
            b.PointerPressed += (_, e) => { sel = idx; Paint(); _ = Connect(); e.Handled = true; };
            list.Children.Add(b);
        }
    }

    static string Esc(string x) => SecurityElement.Escape(x) ?? "";

    async Task Connect(string? password = null)
    {
        if (busy || sel >= nets.Count) return;
        var n = nets[sel];
        bool open = n.Auth.Contains("Open", StringComparison.OrdinalIgnoreCase);
        if (!n.Known && !open && password == null) { Ask(n.Name); return; }
        busy = true; Say("Connecting to " + n.Name + "...");
        var msg = await Task.Run(() =>
        {
            try
            {
                if (!n.Known)
                {
                    string authx = open ? "open" : n.Auth.Contains("WPA3") ? "WPA3SAE" : "WPA2PSK";
                    string xml = "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + Esc(n.Name) + "</name><SSIDConfig><SSID><name>" + Esc(n.Name) + "</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>auto</connectionMode><MSM><security><authEncryption><authentication>" + authx + "</authentication><encryption>" + (open ? "none" : "AES") + "</encryption><useOneX>false</useOneX></authEncryption>"
                        + (open ? "" : "<sharedKey><keyType>passphrase</keyType><protected>false</protected><keyMaterial>" + Esc(password ?? "") + "</keyMaterial></sharedKey>") + "</security></MSM></WLANProfile>";
                    var f = Path.Combine(Path.GetTempPath(), "mhp-wifi-" + Guid.NewGuid().ToString("N") + ".xml");
                    try { File.WriteAllText(f, xml); Run("wlan add profile filename=\"" + f + "\""); }
                    finally { try { File.Delete(f); } catch { } }   // the password must not stay in a file
                }
                var o = Run("wlan connect name=\"" + n.Name.Replace("\"", "") + "\"");
                return o.Contains("successfully", StringComparison.OrdinalIgnoreCase) ? "Connecting to " + n.Name + ". Give it a few seconds." : "Could not connect: " + o.Trim();
            }
            catch (Exception e) { return "Could not connect: " + e.Message; }
        });
        busy = false; Say(msg);
        await Task.Delay(4000);
        await Refresh();
    }

    void Ask(string name)
    {
        asking = name;
        box = new TextBox { Watermark = "Password for " + name + ", then press Enter", FontSize = 17, Margin = new Thickness(0, 12, 0, 0), MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left, PasswordChar = '•' };
        Action commit = () => { var p = box?.Text ?? ""; End(); if (p.Length > 0) _ = Connect(p); };
        Action cancel = () => End();
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; commit(); } else if (e.Key == Key.Escape) { e.Handled = true; cancel(); } };
        osk = new OskPanel(box, commit, cancel);
        host.Children.Add(box); host.Children.Add(osk);
        Paint();
        Dispatcher.UIThread.Post(() => box.Focus());
    }

    void End()
    {
        asking = null;
        if (box != null) host.Children.Remove(box);
        if (osk != null) host.Children.Remove(osk);
        box = null; osk = null;
        Paint();
    }

    public void OnKey(Key key)
    {
        if (asking != null) { osk?.OnKey(key); return; }
        if (key == Key.Escape || key == Key.Back) { back(); return; }
        if (key == Key.X) { _ = Refresh(); return; }
        if (nets.Count == 0) return;
        if (key == Key.Down && sel < nets.Count - 1) sel++;
        else if (key == Key.Up && sel > 0) sel--;
        else if (key == Key.Enter || key == Key.Space) { _ = Connect(); return; }
        else return;
        Paint();
    }
}
