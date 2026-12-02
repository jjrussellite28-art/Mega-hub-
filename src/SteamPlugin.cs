using Avalonia.Controls;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MegaHubPlus;

public record SteamFriend(string Id, string Name, string? Avatar, int State, string? Game);
public record SteamGame(int AppId, string Name, int Minutes);
public record SteamAch(string Name, string Desc, bool Done);

// Steam plugin: friends, playtime and achievements through Steam's own free Web API.
// Each person pastes THEIR OWN key (free at steamcommunity.com/dev/apikey). It stays on their PC; nothing is built into the app.
static class SteamApi
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(25) };

    public static bool Ready(AppSettings s) => !string.IsNullOrEmpty(s.SteamKey) && !string.IsNullOrEmpty(SteamId(s));

    // the account Steam last signed in on this PC, unless you typed one
    public static string? SteamId(AppSettings s)
    {
        if (!string.IsNullOrEmpty(s.SteamId64)) return s.SteamId64;
        try
        {
            var dir = GameLibrary.SteamPath(); if (dir == null) return null;
            var f = Path.Combine(dir, "config", "loginusers.vdf"); if (!File.Exists(f)) return null;
            var txt = File.ReadAllText(f);
            var m = Regex.Match(txt, "\"(7656\\d{13})\"\\s*\\{[^}]*?\"MostRecent\"\\s*\"1\"", RegexOptions.Singleline);
            if (m.Success) return m.Groups[1].Value;
            var any = Regex.Match(txt, "\"(7656\\d{13})\"");
            return any.Success ? any.Groups[1].Value : null;
        }
        catch { return null; }
    }

    static async Task<JsonElement?> Get(string url)
    {
        try
        {
            using var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            using var d = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return d.RootElement.Clone();
        }
        catch (Exception ex) { AppLog.Write("steam api: " + ex.Message.Replace(url, "")); return null; }
    }

    static string? Str(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static int Int(JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    public static async Task<List<SteamFriend>> Friends(AppSettings s)
    {
        var res = new List<SteamFriend>();
        var k = Uri.EscapeDataString(s.SteamKey!); var id = SteamId(s);
        var fl = await Get($"https://api.steampowered.com/ISteamUser/GetFriendList/v1/?key={k}&steamid={id}&relationship=friend");
        if (fl == null || !fl.Value.TryGetProperty("friendslist", out var l) || !l.TryGetProperty("friends", out var fr)) return res;
        var ids = fr.EnumerateArray().Select(f => Str(f, "steamid")).Where(x => x != null).ToList();
        for (int i = 0; i < ids.Count; i += 100)
        {
            var batch = string.Join(",", ids.Skip(i).Take(100));
            var ps = await Get($"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/?key={k}&steamids={batch}");
            if (ps != null && ps.Value.TryGetProperty("response", out var r) && r.TryGetProperty("players", out var pl))
                foreach (var p in pl.EnumerateArray()) res.Add(new SteamFriend(Str(p, "steamid") ?? "", Str(p, "personaname") ?? "?", Str(p, "avatarfull"), Int(p, "personastate"), Str(p, "gameextrainfo")));
        }
        return res.OrderByDescending(f => f.Game != null).ThenByDescending(f => f.State > 0).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task<List<SteamGame>> Owned(AppSettings s)
    {
        var res = new List<SteamGame>();
        var j = await Get($"https://api.steampowered.com/IPlayerService/GetOwnedGames/v1/?key={Uri.EscapeDataString(s.SteamKey!)}&steamid={SteamId(s)}&include_appinfo=1&include_played_free_games=1");
        if (j != null && j.Value.TryGetProperty("response", out var r) && r.TryGetProperty("games", out var gs))
            foreach (var g in gs.EnumerateArray()) res.Add(new SteamGame(Int(g, "appid"), Str(g, "name") ?? "?", Int(g, "playtime_forever")));
        return res.OrderByDescending(g => g.Minutes).ToList();
    }

    public static async Task<(List<SteamAch> list, string note)> Achievements(AppSettings s, int appId)
    {
        var res = new List<SteamAch>();
        var j = await Get($"https://api.steampowered.com/ISteamUserStats/GetPlayerAchievements/v1/?key={Uri.EscapeDataString(s.SteamKey!)}&steamid={SteamId(s)}&appid={appId}&l=english");
        if (j == null) return (res, "No achievements for this game, or your Steam game details are private.");
        if (j.Value.TryGetProperty("playerstats", out var ps) && ps.TryGetProperty("achievements", out var a))
            foreach (var x in a.EnumerateArray()) res.Add(new SteamAch(Str(x, "name") ?? Str(x, "apiname") ?? "?", Str(x, "description") ?? "", Int(x, "achieved") == 1));
        return (res.OrderByDescending(x => x.Done).ToList(), "No achievements for this game.");
    }
}

// the Friends tab
public static class FriendsScreen
{
    public static PickView Create(AppSettings s, Action back, Action<Control> show, HintBar hints, Action<string> web)
    {
        PickView? v = null;
        bool games = false;
        string Art(int id) => $"https://cdn.cloudflare.steamstatic.com/steam/apps/{id}/library_600x900.jpg";

        async Task Load()
        {
            if (!SteamApi.Ready(s) && string.IsNullOrEmpty(s.XblKey))
            {
                v!.SetItems(new List<PickItem> { new("Connect Steam", "Press A to add your key", null, "key") }, "Get your own free Steam Web API key at steamcommunity.com/dev/apikey and paste it here. It stays on this PC.");
                return;
            }
            v!.Say("Loading...");
            if (games && !SteamApi.Ready(s)) v.SetItems(new List<PickItem>(), "Playtime and achievements need your Steam key (Settings › Accounts & Add-ons).");
            else if (games)
                v.SetItems((await SteamApi.Owned(s)).Select(g => new PickItem(g.Name, (g.Minutes / 60.0).ToString("0.#") + " hours played", Art(g.AppId), g)).ToList(), "No games found. Is your Steam game list public?");
            else
                v.SetItems((SteamApi.Ready(s) ? await SteamApi.Friends(s) : new List<SteamFriend>()).Concat(string.IsNullOrEmpty(s.XblKey) ? new List<SteamFriend>() : await Xbl.Friends(s)).Select(f => new PickItem(f.Name, f.Game != null ? "Playing " + f.Game : f.State > 0 ? "Online" : "Offline", f.Avatar, f)).ToList(), "No friends found. Is your Steam friends list public?");
        }

        v = new PickView(s, "Friends", "Steam friends and what they are playing. X switches to your playtime.", true, back, it =>
        {
            if (it.Tag as string == "key") { v!.AskText("Paste your Steam Web API key, then Done", k => { s.SteamKey = k.Trim(); s.Save(); _ = Load(); }); return; }
            if (it.Tag is SteamGame g)
            {
                var av = new PickView(s, g.Name, "Your achievements", false, () => show(v!), _ => { }, hints);
                show(av); av.Say("Loading...");
                _ = Task.Run(async () => { var (l, note) = await SteamApi.Achievements(s, g.AppId); av.SetItems(l.Select(a => new PickItem((a.Done ? "✓  " : "") + a.Name, a.Desc, null, a)).ToList(), note); });
            }
        }, hints);
        v.OnX = () => { games = !games; v!.SetTitle(games ? "My playtime" : "Friends", games ? "Pick a game to see your achievements. X switches back." : "Steam friends and what they are playing. X switches to your playtime."); _ = Load(); };
        v.OnY = () => { if (SteamApi.Ready(s)) v!.AskText("Paste a new Steam key (or type OFF to disconnect), then Done", k => { if (k.Trim().ToUpperInvariant() == "OFF") s.SteamKey = null; else s.SteamKey = k.Trim(); s.Save(); _ = Load(); }); };
        v.SetCustomHints(("A", "Enter", "Open"), ("X", "X", "Friends / Playtime"), ("Y", "Y", "Change key"), ("B", "Esc", "Back"));
        _ = Task.Run(Load);
        return v;
    }
}
