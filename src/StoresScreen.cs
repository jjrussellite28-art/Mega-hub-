using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace MegaHubPlus;

// Stores tab: each game store with how many of your games are installed.
// For Steam (with your own key) it also lists games you own that are not installed; A starts Steam's own install.
public static class StoresScreen
{
    record Store(string Name, string? Source, string Open);

    static readonly Store[] All =
    {
        new("Steam", "Steam", "steam://open/main"),
        new("Epic Games", "Epic Games", "com.epicgames.launcher://"),
        new("GOG", "GOG", "goggalaxy://"),
        new("Xbox", "Xbox", "ms-windows-store://home"),
        new("Ubisoft", "Ubisoft", "uplay://"),
        new("EA", "EA", ""),
        new("Rockstar", "Rockstar", ""),
        new("itch.io", "itch.io", "https://itch.io/my-purchases"),
    };

    // Steam games carry an app id and no source name
    static string? SrcOf(Game g) => g.Source ?? (g.AppId != null ? "Steam" : null);

    static void Run(string u) { try { if (u != "") Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch { } }

    public static PickView Create(AppSettings s, Action back, Action<Control> show, HintBar hints)
    {
        PickView? v = null;
        List<PickItem> Home()
        {
            var games = GameLibrary.Games;
            return All.Select(st => new PickItem(st.Name, games.Count(g => SrcOf(g) == st.Source) + " installed", null, st)).ToList();
        }

        v = new PickView(s, "Stores", "Your game stores and what is installed. A opens one.", false, back, it =>
        {
            if (it.Tag is not Store st) return;
            PickView? sub = null;
            sub = new PickView(s, st.Name, "Installed games. X opens the store app.", false, () => show(v!), it2 =>
            {
                if (it2.Tag is ItchGame ig) { Run(ig.Url); sub!.Say("Opening " + ig.Title + " on itch.io."); }
                else if (it2.Tag is SteamGame sg) { Run("steam://install/" + sg.AppId); sub!.Say("Opening Steam's install window for " + sg.Name + "."); }
                else if (it2.Tag is Game) sub!.Say("Already installed. Launch it from Games.");
            }, hints);
            sub.OnX = () => Run(st.Open);
            sub.SetCustomHints(("A", "Enter", "Install"), ("X", "X", "Open store"), ("B", "Esc", "Back"));
            show(sub);
            if (st.Source == "itch.io")
            {
                if (string.IsNullOrEmpty(s.ItchKey)) { sub.SetItems(new(), "Add your itch.io API key in Settings › Accounts & Add-ons to see the games you own."); return; }
                sub.SetCustomHints(("A", "Enter", "Open page"), ("X", "X", "My purchases"), ("B", "Esc", "Back"));
                sub.Say("Loading your itch.io games...");
                _ = Task.Run(async () => { var og = await Itch.Owned(s); Avalonia.Threading.Dispatcher.UIThread.Post(() => { sub!.SetItems(og.Select(x => new PickItem(x.Title, "Owned  ·  A opens its page", x.Cover, x)).ToList(), "No itch.io games found."); }); });
                return;
            }
            var inst = GameLibrary.Games.Where(g => SrcOf(g) == st.Source).ToList();
            var items = inst.Select(g => new PickItem(g.Title, "Installed", g.CoverPath, g)).ToList();
            sub.SetItems(items, "Nothing installed from " + st.Name + " was found.");
            if (st.Source == "Steam" && SteamApi.Ready(s))
            {
                sub.Say("Loading your Steam library...");
                _ = Task.Run(async () =>
                {
                    var owned = await SteamApi.Owned(s);
                    var have = inst.Select(g => g.AppId).ToHashSet();
                    var missing = owned.Where(o => !have.Contains(o.AppId.ToString()))
                        .Select(o => new PickItem(o.Name, "Not installed  ·  A installs", "https://cdn.cloudflare.steamstatic.com/steam/apps/" + o.AppId + "/library_600x900.jpg", o)).ToList();
                    Avalonia.Threading.Dispatcher.UIThread.Post(() => { sub!.SetItems(items.Concat(missing).ToList(), ""); sub.Say(owned.Count + " owned, " + missing.Count + " not installed."); });
                });
            }
            else if (st.Source == "Steam") sub.Say("Add your Steam key in Settings › Accounts & Add-ons to also see games you own but have not installed.");
        }, hints);
        v.SetItems(Home(), "");
        v.SetCustomHints(("A", "Enter", "Open"), ("B", "Esc", "Back"));
        return v;
    }
}
