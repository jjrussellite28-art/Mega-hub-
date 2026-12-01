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

// YouTube inside Mega Hub +: the official site, locked to YouTube / Google addresses (see YtScope).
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


// Web apps that open full window and stay on their own site (no address bar). Exit with Alt+1, Alt+Home, Browser Home or Start.
public static class SiteScope
{
    static readonly (string label, string[] hosts)[] sites =
    {
        ("Tubi", new[] { "tubitv.com", "tubi.tv", "tubi.io", "adrise.tv", "tubitvstatic.com", "google.com", "gstatic.com", "doubleclick.net" }),
        ("Pluto TV", new[] { "pluto.tv", "plutotv.net", "pluto.tv.cdn.cloudflare.net", "google.com", "gstatic.com", "doubleclick.net" }),
        ("Twitch", new[] { "twitch.tv", "ttvnw.net", "jtvnw.net", "twitchcdn.net", "twitchsvc.net", "twitchapps.com", "google.com", "gstatic.com" }),
    };

    static int PrimaryCount(string label) => label == "Tubi" ? 2 : label == "Pluto TV" ? 2 : 1;   // the first hosts in each list are the site itself

    public static (string label, Func<string, bool> allows)? For(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return null;
        var h = u.Host.ToLowerInvariant();
        if (h == "youtube.com" || h.EndsWith(".youtube.com")) return ("YouTube", YtScope.Allows);
        foreach (var (label, hosts) in sites)
        {
            if (!hosts.Take(PrimaryCount(label)).Any(d => h == d || h.EndsWith("." + d))) continue;
            Func<string, bool> allow = x =>
            {
                if (x.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase)) return true;
                if (!Uri.TryCreate(x, UriKind.Absolute, out var v) || v.Scheme != "https") return false;
                var hh = v.Host.ToLowerInvariant();
                return hosts.Any(d => hh == d || hh.EndsWith("." + d));
            };
            return (label, allow);
        }
        return null;
    }
}

// The official YouTube player page used for game trailers.
public static class YtPlayerPage
{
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
}
