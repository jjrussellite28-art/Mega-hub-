using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Microsoft.Web.WebView2.Core;

namespace MegaHubPlus;

// The web engine (Microsoft Edge WebView2) placed inside an Avalonia window.
class WebViewHost : NativeControlHost
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);

    IntPtr child;
    CoreWebView2Controller? ctl;
    readonly string start;
    public string Url { get; private set; }
    public Action<string>? Changed;
    public Action<string>? Failed;
    // optional: keep navigation inside a set of sites, a separate profile folder, extra engine switches, a hook to set things up before the first page
    public Func<string, bool>? Scope;
    public Action<string>? Blocked;
    public Action<uint, bool>? Accel;
    public Action<CoreWebView2>? Ready;
    readonly string folder, args;
    bool priv;

    public WebViewHost(string url, string folder = "webview", string args = "") { start = url; Url = url; this.folder = folder; this.args = args; }

    public void Stop() { try { Web?.Navigate("about:blank"); } catch { } }

    public CoreWebView2? Web => ctl?.CoreWebView2;

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        child = CreateWindowEx(0, "static", "", 0x40000000 | 0x10000000 | 0x02000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        _ = InitAsync();
        return new PlatformHandle(child, "HWND");
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        var top = VisualRoot as Window;
        try { if (priv) _ = ctl?.CoreWebView2?.Profile.ClearBrowsingDataAsync(); } catch { }
        try { ctl?.Close(); } catch { }
        ctl = null;
        if (child != IntPtr.Zero) DestroyWindow(child);
        child = IntPtr.Zero;
        // the web view owned the keyboard focus; give it back so the controller keeps working without a mouse click
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try { var h = top?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero; if (h != IntPtr.Zero) SetFocus(h); top?.Activate(); top?.Focus(); } catch { }
        });
    }

    async Task InitAsync()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", folder);
            var env = await CoreWebView2Environment.CreateAsync(null, data, args.Length > 0 ? new CoreWebView2EnvironmentOptions(args) : null);
            ctl = await env.CreateCoreWebView2ControllerAsync(child);
            Resize();
            ctl.IsVisible = true;
            var w = ctl.CoreWebView2;
            w.Settings.AreDevToolsEnabled = false;
            // the plain browser keeps nothing: no saved passwords or form data, and cookies, logins, history and cache are wiped every time it opens and closes
            priv = folder == "webview" && Scope == null;
            if (priv)
            {
                w.Settings.IsPasswordAutosaveEnabled = false; w.Settings.IsGeneralAutofillEnabled = false;
                BrowserSafety.Apply(w);
                try { await w.Profile.ClearBrowsingDataAsync(); } catch { }
            }
            w.SourceChanged += (_, _) => { Url = w.Source; Changed?.Invoke(w.Source); };
            w.NewWindowRequested += (_, e) => { e.Handled = true; if (priv && BrowserSafety.Popups && !e.IsUserInitiated) return; if (Scope != null && !Scope(e.Uri)) { Blocked?.Invoke(e.Uri); return; } w.Navigate(e.Uri); };   // stay in this one view
            w.NavigationStarting += (_, e) => { if (priv && BrowserSafety.NotSecure(e.Uri)) { e.Cancel = true; Failed?.Invoke("Blocked: that page is not secure (http). Only https pages open."); return; } if (Scope != null && !Scope(e.Uri)) { e.Cancel = true; Blocked?.Invoke(e.Uri); } };
            ctl.AcceleratorKeyPressed += (_, e) => { if (Accel != null && e.KeyEventKind is CoreWebView2KeyEventKind.KeyDown or CoreWebView2KeyEventKind.SystemKeyDown) Accel(e.VirtualKey, e.KeyEventKind == CoreWebView2KeyEventKind.SystemKeyDown); };
            Ready?.Invoke(w);
            if (start.Length > 0) w.Navigate(start);
        }
        catch (Exception ex)
        {
            AppLog.Write("webview: " + ex.Message);
            Failed?.Invoke("The web engine (Microsoft Edge WebView2) could not start. Install the WebView2 Runtime from Microsoft, or use Web browser (default) in Apps.");
        }
    }

    void Resize()
    {
        if (ctl == null) return;
        double s = (VisualRoot as TopLevel)?.RenderScaling ?? 1;
        ctl.Bounds = new System.Drawing.Rectangle(0, 0, Math.Max(1, (int)(Bounds.Width * s)), Math.Max(1, (int)(Bounds.Height * s)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var r = base.ArrangeOverride(finalSize);
        Resize();
        return r;
    }

    public void Go(string input)
    {
        var t = input.Trim();
        if (t.Length == 0) return;
        string url;
        if (t.Contains("://")) url = t;
        else if (!t.Contains(' ') && t.Contains('.')) url = "https://" + t;
        else url = "https://www.google.com/search?q=" + Uri.EscapeDataString(t);
        if (Web != null) Web.Navigate(url); else Failed?.Invoke("The web page is not ready yet.");
    }
}

// The built-in browser. Pad: left stick moves the pointer, A clicks, B goes back, Y types a web address,
// LB/RB back and forward, D-pad scrolls.
public class BrowserView : Grid, IKeyHandler
{
    readonly WebViewHost web;
    readonly Action close;
    readonly TextBlock title = Ui.Text("", 15, false, "#D5E6FB");
    readonly TextBlock note = Ui.Text("", 15, false, "#FFD0A0");
    readonly StackPanel addr = new() { IsVisible = false };
    readonly TextBox box = new() { FontSize = 18, Watermark = "Type a web address or what to search for, then Enter", Margin = new Thickness(0, 6, 0, 0) };
    OskPanel? osk;
    public Func<string, bool>? OnText;
    readonly Action? home;
    readonly bool scoped;

    public BrowserView(AppSettings s, string url, Action close, HintBar hints, string label = "Browser", Func<string, bool>? scope = null, Action? home = null)
    {
        this.close = close; this.home = home; scoped = scope != null; BrowserSafety.S = s;
        Background = Ui.B("#07111E");
        RowDefinitions = new RowDefinitions("Auto,Auto,*");
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(18, 10) };
        top.Children.Add(Ui.Text(label, 20, true));
        title.Margin = new Thickness(16, 0); title.TextTrimming = TextTrimming.CharacterEllipsis; Grid.SetColumn(title, 1); top.Children.Add(title);
        var clock = Ui.Clock(); clock.FontSize = 18; Grid.SetColumn(clock, 2); top.Children.Add(clock);
        Children.Add(top);
        if (scope != null) top.IsVisible = false;   // official YouTube: the page gets the whole window

        addr.Margin = new Thickness(18, 0);
        addr.Children.Add(box);
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Commit(); }
            else if (e.Key == Key.Escape) { e.Handled = true; CloseAddr(); }
        };
        Grid.SetRow(addr, 1); Children.Add(addr);

        web = new WebViewHost(url);
        web.Changed = u => Avalonia.Threading.Dispatcher.UIThread.Post(() => title.Text = u);
        web.Failed = m => Avalonia.Threading.Dispatcher.UIThread.Post(() => { note.Text = m; title.Text = m; });
        web.Scope = scope;
        web.Blocked = u => Avalonia.Threading.Dispatcher.UIThread.Post(() => title.Text = "Blocked: that address is outside YouTube (" + (Uri.TryCreate(u, UriKind.Absolute, out var bu) ? bu.Host : u) + ")");
        if (scoped) web.Accel = (vk, alt) => { if (vk == 0xAC || (alt && (vk == 0x24 || vk == 0x31))) Avalonia.Threading.Dispatcher.UIThread.Post(() => OnKey(Key.Home)); };   // Browser Home key or Alt+Home work even while the page has focus
        if (scoped)
        {
            // a short reminder in the corner of the page for the first few seconds: how to leave
            web.Ready = w =>
            {
                bool shown = false;
                w.NavigationCompleted += (_, _) =>
                {
                    if (shown) return; shown = true;
                    _ = w.ExecuteScriptAsync("(function(){var d=document.createElement('div');d.textContent='Leave: Alt+1  or  Start (≡) on the controller';d.style.cssText='position:fixed;right:16px;bottom:16px;z-index:2147483647;background:rgba(10,20,40,.92);color:#fff;font:600 16px Segoe UI,Arial;padding:10px 16px;border-radius:10px;border:1px solid #6EBCFF;transition:opacity .6s';document.body.appendChild(d);setTimeout(function(){d.style.opacity=0},4000);setTimeout(function(){d.remove()},4800)})()");
                };
            };
        }
        if (!scoped)
        {
            // optional: read the page text (only to find your own key on a "get your key" page; nothing else is kept or sent)
            web.Ready = w => w.NavigationCompleted += (_, _) =>
            {
                if (OnText == null) return;
                foreach (var delay in new[] { 1500, 5000 })
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(delay);
                        try
                        {
                            string? txt = null;
                            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () => { var j = await w.ExecuteScriptAsync("document.body ? document.body.innerText : ''"); txt = System.Text.Json.JsonSerializer.Deserialize<string>(j); });
                            if (txt != null && OnText != null && OnText(txt)) OnText = null;
                        }
                        catch { }
                    });
            };
        }
        Grid.SetRow(web, 2); Children.Add(web);
        title.Text = url;

        PcTools.RightClick = false;           // B means Back here
        if (!PcTools.MouseOn) PcTools.ToggleMouse();
        if (scoped) hints.Set(("A", "Enter", "Click"), ("B", "Esc", "Back"), ("Y", "Y", "Search"), ("LB", "PageUp", "Back page"), ("RB", "PageDown", "Forward"), ("≡", "Alt+1", "Home"));
        else hints.Set(("A", "Enter", "Click"), ("B", "Esc", "Back"), ("Y", "Y", "Address"), ("LB", "PageUp", "Back page"), ("RB", "PageDown", "Forward"));
        DetachedFromVisualTree += (_, _) => { if (scoped) web.Stop(); PcTools.RightClick = true; if (PcTools.MouseOn) PcTools.ToggleMouse(); };
    }

    void OpenAddr()
    {
        addr.IsVisible = true;
        box.Text = "";
        addr.Children.Remove(osk!);
        osk = new OskPanel(box, Commit, CloseAddr);
        addr.Children.Add(osk);
        if (PcTools.MouseOn) PcTools.ToggleMouse();   // sticks move the keyboard, not the pointer
        Avalonia.Threading.Dispatcher.UIThread.Post(() => box.Focus());
    }

    void CloseAddr()
    {
        addr.IsVisible = false; osk = null;
        if (!PcTools.MouseOn) PcTools.ToggleMouse();
    }

    void Commit()
    {
        var t = box.Text ?? ""; CloseAddr();
        if (scoped) { if (t.Trim().Length > 0) web.Web?.Navigate("https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(t.Trim())); }
        else web.Go(t);
    }

    void Leave(Action? to) { if (scoped) web.Stop(); (to ?? close)(); }

    public void OnKey(Key key)
    {
        if (addr.IsVisible) { osk?.OnKey(key); return; }
        var w = web.Web;
        switch (key)
        {
            case Key.Escape: if (w != null && w.CanGoBack) w.GoBack(); else Leave(null); break;
            case Key.Home: if (scoped) Leave(home); break;
            case Key.Y: OpenAddr(); break;
            case Key.PageUp: if (w != null && w.CanGoBack) w.GoBack(); break;
            case Key.PageDown: if (w != null && w.CanGoForward) w.GoForward(); break;
            case Key.Down: _ = w?.ExecuteScriptAsync("window.scrollBy(0,260)"); break;
            case Key.Up: _ = w?.ExecuteScriptAsync("window.scrollBy(0,-260)"); break;
            case Key.S: if (scoped) Leave(home); else close(); break;
        }
    }
}
