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

    IntPtr child;
    CoreWebView2Controller? ctl;
    readonly string start;
    public string Url { get; private set; }
    public Action<string>? Changed;
    public Action<string>? Failed;

    public WebViewHost(string url) { start = url; Url = url; }

    public CoreWebView2? Web => ctl?.CoreWebView2;

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        child = CreateWindowEx(0, "static", "", 0x40000000 | 0x10000000 | 0x02000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        _ = InitAsync();
        return new PlatformHandle(child, "HWND");
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        try { ctl?.Close(); } catch { }
        ctl = null;
        if (child != IntPtr.Zero) DestroyWindow(child);
        child = IntPtr.Zero;
    }

    async Task InitAsync()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "webview");
            var env = await CoreWebView2Environment.CreateAsync(null, data);
            ctl = await env.CreateCoreWebView2ControllerAsync(child);
            Resize();
            ctl.IsVisible = true;
            var w = ctl.CoreWebView2;
            w.Settings.AreDevToolsEnabled = false;
            w.SourceChanged += (_, _) => { Url = w.Source; Changed?.Invoke(w.Source); };
            w.NewWindowRequested += (_, e) => { e.Handled = true; w.Navigate(e.Uri); };   // stay in this one view
            w.Navigate(start);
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

    public BrowserView(AppSettings s, string url, Action close, HintBar hints)
    {
        this.close = close;
        Background = Ui.B("#07111E");
        RowDefinitions = new RowDefinitions("Auto,Auto,*");
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(18, 10) };
        top.Children.Add(Ui.Text("Browser", 20, true));
        title.Margin = new Thickness(16, 0); title.TextTrimming = TextTrimming.CharacterEllipsis; Grid.SetColumn(title, 1); top.Children.Add(title);
        var clock = Ui.Clock(); clock.FontSize = 18; Grid.SetColumn(clock, 2); top.Children.Add(clock);
        Children.Add(top);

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
        Grid.SetRow(web, 2); Children.Add(web);
        title.Text = url;

        PcTools.RightClick = false;           // B means Back here
        if (!PcTools.MouseOn) PcTools.ToggleMouse();
        hints.Set(("A", "Enter", "Click"), ("B", "Esc", "Back"), ("Y", "Y", "Address"), ("LB", "PageUp", "Back page"), ("RB", "PageDown", "Forward"));
        DetachedFromVisualTree += (_, _) => { PcTools.RightClick = true; if (PcTools.MouseOn) PcTools.ToggleMouse(); };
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

    void Commit() { var t = box.Text ?? ""; CloseAddr(); web.Go(t); }

    public void OnKey(Key key)
    {
        if (addr.IsVisible) { osk?.OnKey(key); return; }
        var w = web.Web;
        switch (key)
        {
            case Key.Escape: if (w != null && w.CanGoBack) w.GoBack(); else close(); break;
            case Key.Y: OpenAddr(); break;
            case Key.PageUp: if (w != null && w.CanGoBack) w.GoBack(); break;
            case Key.PageDown: if (w != null && w.CanGoForward) w.GoForward(); break;
            case Key.Down: _ = w?.ExecuteScriptAsync("window.scrollBy(0,260)"); break;
            case Key.Up: _ = w?.ExecuteScriptAsync("window.scrollBy(0,-260)"); break;
            case Key.S: close(); break;
        }
    }
}
