using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;

namespace MegaHubPlus;

// Two ways to use YouTube without leaving Mega Hub +:
//  1. YouTube Website: the official site in the built-in web engine, kept to YouTube / Google addresses (see Scope).
//  2. Guest Browse: public videos without an account, a local Watch later list, pasted links, played with the official YouTube player.
public static class YtScope
{
    static readonly string[] hosts = { "youtube.com", "youtu.be", "youtube-nocookie.com", "google.com", "gstatic.com", "googleusercontent.com", "ytimg.com", "googlevideo.com", "ggpht.com" };
    public static bool Allows(string url)
    {
        if (url.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase)) return true;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != "https") return false;
        var h = u.Host.ToLowerInvariant();
        return hosts.Any(d => h == d || h.EndsWith("." + d));
    }
}

public class YtGuestView : Grid, IKeyHandler
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(12) };
    static readonly Regex idRx = new(@"^[A-Za-z0-9_-]{11}$");

    readonly AppSettings s;
    readonly Action back, home;
    readonly Action<string> openOnYouTube;
    readonly HintBar hints;
    readonly PickView list;
    readonly Grid stage = new() { IsVisible = false, Background = Ui.B("#000000"), RowDefinitions = new RowDefinitions("Auto,*") };
    readonly TextBlock stageTitle = Ui.Text("", 18, true);
    readonly Border errBox = new() { IsVisible = false, Background = Ui.B("#F0101C30"), BorderBrush = Ui.B("#88FFB0A0"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(26, 18), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock errText = Ui.Text("", 20, true, "#FFD0A0");
    WebViewHost? player;
    YtItem? playing;
    bool failed, started;
    List<YtItem> shown = new();
    bool laterView;
    DispatcherTimer? watchdog;

    string? Key_ => !string.IsNullOrWhiteSpace(s.YtApiKey) ? s.YtApiKey : Environment.GetEnvironmentVariable("MEGAHUB_YT_API_KEY");

    public YtGuestView(AppSettings s, Action back, Action home, Action<string> openOnYouTube, HintBar hints)
    {
        this.s = s; this.back = back; this.home = home; this.openOnYouTube = openOnYouTube; this.hints = hints;
        Background = Ui.B("#07111E");
        list = new PickView(s, "Guest Browse", "", true, back, Choose, hints, Search);
        list.Landscape = true;
        list.OnLb = AddLater;
        list.OnX = RemoveLater;
        list.OnY = () => list.AskText("Search, or paste a YouTube link", q => _ = Search(q));
        list.OnStart = () => Leave(home);
        list.SetCustomHints(("A", "Enter", "Watch"), ("Y", "Y", "Search / paste"), ("LB", "PageUp", "Watch later +"), ("X", "X", "Remove"), ("≡", "S", "Home"), ("B", "Esc", "Back"));
        Children.Add(list);

        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(18, 10) };
        bar.Children.Add(stageTitle); stageTitle.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
        var clk = Ui.Clock(); clk.FontSize = 18; Grid.SetColumn(clk, 1); bar.Children.Add(clk);
        stage.Children.Add(bar);
        var ec = new StackPanel { Spacing = 8 };
        ec.Children.Add(errText);
        ec.Children.Add(Ui.Text("A  Open on YouTube      B  Back to the list", 17, false, "#D5E6FB"));
        errBox.Child = ec; Grid.SetRow(errBox, 1); stage.Children.Add(errBox);
        Children.Add(stage);
        DetachedFromVisualTree += (_, _) => StopPlayer();

        SetTitle();
        _ = Featured();
    }

    void SetTitle() => list.SetTitle("Guest Browse", Key_ == null
        ? "No sign-in needed. Y pastes a YouTube link or searches your saved videos. (Searching all of YouTube needs a YouTube Data API key.)"
        : "No sign-in needed. Y searches YouTube or pastes a link.");

    void Fill(List<YtItem> items, string empty)
    {
        shown = items;
        var rows = new List<PickItem>
        {
            new("Watch later", s.YtLater.Count + " saved on this PC", null, "later"),
        };
        rows.AddRange(items.Select(i => new PickItem(i.Title, (i.Channel + (i.Length.Length > 0 ? "  ·  " + i.Length : "")).Trim(), i.Thumb, i)));
        list.SetItems(rows, empty);
    }

    List<YtItem> Saved() => s.YtLater.Select(h => new YtItem(IdOf(h.Url) ?? "", h.Name, "Watch later", IdOf(h.Url) is string id ? "https://i.ytimg.com/vi/" + id + "/mqdefault.jpg" : null, 0)).Where(i => i.Id.Length > 0).ToList();

    async Task Featured()
    {
        laterView = false;
        if (Key_ == null) { Fill(Saved(), "Y pastes a YouTube link. Videos you save with LB show up here."); return; }
        list.Say("Loading popular videos...");
        var r = await Api("videos?part=snippet,contentDetails&chart=mostPopular&maxResults=24");
        Fill(r ?? Saved(), "Nothing to show.");
    }

    // youtube.com/watch?v=, youtu.be/, /shorts/, /embed/, /live/ or a bare 11 character id
    public static string? IdOf(string t)
    {
        t = t.Trim();
        if (idRx.IsMatch(t)) return t;
        if (!Uri.TryCreate(t.Contains("://") ? t : "https://" + t, UriKind.Absolute, out var u)) return null;
        var h = u.Host.ToLowerInvariant();
        if (h == "youtu.be") { var x = u.AbsolutePath.Trim('/').Split('/')[0]; return idRx.IsMatch(x) ? x : null; }
        if (!(h == "youtube.com" || h.EndsWith(".youtube.com") || h == "youtube-nocookie.com" || h.EndsWith(".youtube-nocookie.com"))) return null;
        var q = System.Web.HttpUtility.ParseQueryString(u.Query)["v"];
        if (q != null && idRx.IsMatch(q)) return q;
        var parts = u.AbsolutePath.Trim('/').Split('/');
        if (parts.Length >= 2 && (parts[0] is "shorts" or "embed" or "live" or "v") && idRx.IsMatch(parts[1])) return parts[1];
        return null;
    }

    async Task<List<YtItem>?> Api(string call)
    {
        try
        {
            var json = await http.GetStringAsync("https://www.googleapis.com/youtube/v3/" + call + (call.Contains('?') ? "&" : "?") + "key=" + Uri.EscapeDataString(Key_!));
            using var d = JsonDocument.Parse(json);
            var res = new List<YtItem>();
            foreach (var it in d.RootElement.GetProperty("items").EnumerateArray())
            {
                string? id = it.GetProperty("id").ValueKind == JsonValueKind.String ? it.GetProperty("id").GetString() : it.GetProperty("id").TryGetProperty("videoId", out var v) ? v.GetString() : null;
                if (id == null) continue;
                var sn = it.GetProperty("snippet");
                string? th = sn.TryGetProperty("thumbnails", out var tt) && tt.TryGetProperty("medium", out var m) ? m.GetProperty("url").GetString() : null;
                res.Add(new YtItem(id, System.Net.WebUtility.HtmlDecode(sn.GetProperty("title").GetString() ?? ""), sn.TryGetProperty("channelTitle", out var c) ? c.GetString() ?? "" : "", th, 0));
            }
            return res;
        }
        catch (Exception ex)
        {
            AppLog.Write("yt api: " + ex.Message);
            list.Say("YouTube search did not work (check the API key or try later).");
            return null;
        }
    }

    async Task Search(string q)
    {
        q = q.Trim();
        if (q.Length == 0) return;
        var id = IdOf(q);
        if (id != null) { Play(new YtItem(id, "YouTube video", "", null, 0)); return; }
        laterView = false;
        if (Key_ == null)
        {
            var f = Saved().Where(i => i.Title.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            Fill(f, "No saved video matches. Searching all of YouTube needs a YouTube Data API key; pasting a link always works.");
            return;
        }
        list.Say("Searching...");
        var r = await Api("search?part=snippet&type=video&videoEmbeddable=true&safeSearch=moderate&maxResults=24&q=" + Uri.EscapeDataString(q));
        if (r != null) Fill(r, "Nothing found.");
    }

    void Choose(PickItem it)
    {
        if (it.Tag is string)
        {
            laterView = true; Fill(Saved(), "Watch later is empty. Press LB on a video to save it."); return;
        }
        if (it.Tag is YtItem y) Play(y);
    }

    void AddLater()
    {
        if (list.Current?.Tag is YtItem y && y.Id.Length > 0 && !s.YtLater.Any(x => IdOf(x.Url) == y.Id)) { s.YtLater.Insert(0, new MediaLink { Name = y.Title, Url = y.Url }); s.Save(); list.Say("Added to Watch later."); }
    }

    void RemoveLater()
    {
        if (!laterView || list.Current?.Tag is not YtItem y) return;
        s.YtLater.RemoveAll(x => IdOf(x.Url) == y.Id); s.Save(); Fill(Saved(), "Watch later is empty. Press LB on a video to save it.");
    }

    // ---- playing: the official embedded player (its own controls and ads), nothing is blocked or skipped ----
    internal static string PlayerDir()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MegaHubPlus", "ytplayer");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "player.html"), PageHtml);
        return dir;
    }

    const string PageHtml = @"<!doctype html><html><head><meta charset=utf-8><style>html,body{margin:0;height:100%;background:#000;overflow:hidden}#p{width:100%;height:100%}</style></head><body><div id=p></div><script>
var q=new URLSearchParams(location.search),id=q.get('v'),pl;
function post(o){try{chrome.webview.postMessage(JSON.stringify(o))}catch(e){}}
var t=document.createElement('script');t.src='https://www.youtube.com/iframe_api';t.onerror=function(){post({e:'error',c:'load'})};document.head.appendChild(t);
function onYouTubeIframeAPIReady(){pl=new YT.Player('p',{width:'100%',height:'100%',videoId:id,playerVars:{autoplay:1,playsinline:1,rel:0,origin:location.origin},events:{onReady:function(){post({e:'ready'});pl.playVideo()},onStateChange:function(x){post({e:'state',s:x.data})},onError:function(x){post({e:'error',c:x.data})}}})}
window.mhp={toggle:function(){if(!pl)return;pl.getPlayerState()==1?pl.pauseVideo():pl.playVideo()},seek:function(d){if(pl)pl.seekTo(pl.getCurrentTime()+d,true)}};
</script></body></html>";

    void Play(YtItem y)
    {
        if (!idRx.IsMatch(y.Id)) return;
        StopPlayer();
        playing = y; failed = false; started = false;
        stageTitle.Text = y.Title;
        errBox.IsVisible = false;
        string dir;
        try { dir = PlayerDir(); } catch (Exception ex) { AppLog.Write("yt player: " + ex.Message); Fail("The player page could not be prepared."); stage.IsVisible = true; list.IsVisible = false; return; }
        player = new WebViewHost("", "webview-yt-guest", "--autoplay-policy=no-user-gesture-required");
        player.Ready = w =>
        {
            w.SetVirtualHostNameToFolderMapping("mhp.local", dir, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
            w.WebMessageReceived += (_, e) => Avalonia.Threading.Dispatcher.UIThread.Post(() => OnMsg(e.TryGetWebMessageAsString()));
            w.Navigate("https://mhp.local/player.html?v=" + y.Id);
        };
        player.Failed = m => Avalonia.Threading.Dispatcher.UIThread.Post(() => Fail(m));
        Grid.SetRow(player, 1); stage.Children.Add(player);
        stage.Children.Remove(errBox); stage.Children.Add(errBox);
        stage.IsVisible = true; list.IsVisible = false;
        hints.Set(("A", "Enter", "Play / pause"), ("◀▶", "←→", "Seek 10 s"), ("B", "Esc", "Back to list"), ("≡", "S", "Home"));
        watchdog?.Stop();
        watchdog = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        watchdog.Tick += (_, _) => { watchdog!.Stop(); if (!started && !failed) Fail("The YouTube player did not start."); };
        watchdog.Start();
    }

    void OnMsg(string? m)
    {
        if (m == null) return;
        try
        {
            using var d = JsonDocument.Parse(m);
            var e = d.RootElement.GetProperty("e").GetString();
            if (e == "ready" || e == "state") { started = true; }
            else if (e == "error")
            {
                var c = d.RootElement.GetProperty("c").ToString();
                Fail(c switch { "100" => "This video was removed or is private.", "101" or "150" => "The owner does not allow this video to play outside YouTube.", "load" => "Could not reach YouTube. Check the internet connection.", _ => "This video could not be played (code " + c + ")." });
            }
        }
        catch { }
    }

    void Fail(string msg)
    {
        failed = true; errText.Text = msg; errBox.IsVisible = true;
        hints.Set(("A", "Enter", "Open on YouTube"), ("B", "Esc", "Back to list"), ("≡", "S", "Home"));
    }

    void StopPlayer()
    {
        watchdog?.Stop();
        if (player != null)
        {
            player.Stop();
            stage.Children.Remove(player);   // removing the web view closes it, which ends the sound
            player = null;
        }
        playing = null;
    }

    void ToList()
    {
        StopPlayer(); stage.IsVisible = false; errBox.IsVisible = false; list.IsVisible = true;
        list.SetCustomHints(("A", "Enter", "Watch"), ("Y", "Y", "Search / paste"), ("LB", "PageUp", "Watch later +"), ("X", "X", "Remove"), ("≡", "S", "Home"), ("B", "Esc", "Back"));
    }

    void Leave(Action to) { StopPlayer(); to(); }

    public void OnKey(Key key)
    {
        if (key == Key.Home) { Leave(home); return; }
        if (!stage.IsVisible) { list.OnKey(key); return; }
        switch (key)
        {
            case Key.Escape: ToList(); break;
            case Key.S: Leave(home); break;
            case Key.Enter or Key.Space:
                if (failed) { var url = playing?.Url; StopPlayer(); if (url != null) openOnYouTube(url); }
                else _ = player?.Web?.ExecuteScriptAsync("window.mhp&&window.mhp.toggle()");
                break;
            case Key.Left: _ = player?.Web?.ExecuteScriptAsync("window.mhp&&window.mhp.seek(-10)"); break;
            case Key.Right: _ = player?.Web?.ExecuteScriptAsync("window.mhp&&window.mhp.seek(10)"); break;
        }
    }
}
