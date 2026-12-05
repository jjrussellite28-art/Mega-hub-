using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MegaHubPlus;

// Who made what, and the parts Mega Hub + uses.
public class CreditsView : Grid, IKeyHandler, ITopAware
{
    readonly Action back;
    readonly ScrollViewer scroll;
    static readonly (string head, string body)[] Items =
    {
        ("Made by", "Russellite Studio: the idea, the direction and the testing.\nClaude (an AI made by Anthropic) wrote the code from Russellite Studio's instructions. Design mock-ups by ChatGPT (OpenAI)."),
        ("Inspiration", "CouchHUD by kewe87 and Playnite inspired the look and the library features. Mega Hub + is a separate app with its own code, and is not affiliated with or endorsed by either."),
        ("Avalonia UI (MIT)", "The user interface. avaloniaui.net"),
        ("Silk.NET (MIT)", "Controller input through SDL."),
        ("Microsoft Edge WebView2", "The web engine of the built-in browser. Free to use and redistribute under Microsoft's WebView2 licence terms."),
        ("QRCoder (MIT)", "Makes the QR codes (github.com/codebude/QRCoder)."),
        ("chiaki-ng (AGPL-3.0)", "PlayStation home streaming client (github.com/chiaki-ng/chiaki-ng). Runs as its own program, unchanged. Mega Hub + only downloads it from its official page when you press the button."),
        ("Greenlight (MIT)", "Xbox home streaming client by unknownskl (github.com/unknownskl/greenlight). Runs as its own program, unchanged. Mega Hub + only downloads it from its official page when you press the button. Cloud gaming is not used."),
        ("Sunshine and Moonlight (GPL-3)", "Game Stream: Sunshine (github.com/LizardByte/Sunshine) streams this PC; Moonlight (moonlight-stream.org) is the app on your other device. Both run as their own programs, unchanged. Mega Hub + only downloads Sunshine from its official page when you ask."),
        ("mpv (GPL)", "The video player in the Media tab. mpv.io. Source: github.com/mpv-player/mpv. It runs as its own program, unchanged."),
        ("yt-dlp (Unlicense) and QuickJS-ng (MIT)", "Finds YouTube videos and music for the YouTube and Music tabs. yt-dlp: github.com/yt-dlp/yt-dlp. YouTube is a trademark of Google; this app is not affiliated with it."),
        ("Anime4K (MIT) and FSRCNNX (LGPL-3.0+)", "The upscaling shaders in the player. By bloc97 and contributors (github.com/bloc97/Anime4K) and by igv (github.com/igv/FSRCNN-TensorFlow)."),
        ("Cinemeta, Metahub and Trakt", "Movie and show lists and posters (Stremio's public catalogue) and your own Trakt account. You use your own Trakt app. No add-ons are included; links you add are your own."),
        ("TMDB", "This product uses the TMDB API but is not endorsed or certified by TMDB. Studio and network logos come from TMDB, only when you add your own free key. AllDebrid, Premiumize, Jellyfin, Emby and WebDAV are your own accounts and servers; nothing from them is included."),
        ("PikPak (experimental)", "Signs in to your own PikPak account the way PikPak's web app does. The steps were learned from the open-source rclone project (MIT licence, Copyright Nick Craig-Wood and contributors, github.com/rclone/rclone) and written fresh. PikPak has no official sign-in for third-party apps, so it may stop working at any time. Your password is never saved, only the sign-in pass PikPak gives back."),
        ("Your own keys", "Xbox friends (OpenXBL, xbl.io), itch.io games and Discord game status use a key or Application ID that each person makes for themselves and pastes in Settings. Nothing is shipped with the app. Not affiliated with Microsoft, itch.io or Discord."),
        ("YouTube tab", "The subscriptions, history and SponsorBlock ideas come from FreeTube (github.com/FreeTubeApp/FreeTube). No FreeTube code was copied; this is our own code. DeArrow titles come from dearrow.ajay.app (CC BY-NC-SA 4.0). Skipping sponsor parts uses SponsorBlock by Ajay Ramachandran (sponsor.ajay.app, data CC BY-NC-SA 4.0). Videos are fetched with yt-dlp (Unlicense) and played with mpv. Not affiliated with YouTube, Google or FreeTube."),
        ("Game stores", "Steam, Epic, GOG, Xbox app, Ubisoft Connect and EA app are read from your own PC (files and Windows registry) and started through their own launchers. Nothing from them is bundled and you sign in inside each launcher. The idea of reading installed games this way is the same one the MIT-licensed Playnite project uses (github.com/JosefNemec/Playnite); no Playnite code was copied."),
        ("Discord", "The Discord tile opens the real Discord app on your PC (nothing from Discord is bundled), and the in-game menu can send its mute and deafen shortcuts. You sign in inside Discord yourself. Discord is a trademark of Discord Inc.; Mega Hub + is not affiliated with or endorsed by Discord."),
        ("Exophase (Achievements tab)", "The Achievements tab shows exophase.com, their own public website, inside Mega Hub +. Nothing from it is copied. Mega Hub + is not affiliated with or endorsed by Exophase."),
        ("OpenVR (VR overlay)", "The Mega Hub + VR screen uses Valve's OpenVR library (BSD-3-Clause, Copyright (c) Valve Corporation). It needs SteamVR running. Mega Hub + is not affiliated with or endorsed by Valve."),
        ("Steam Web API", "Friends, playtime and achievements use Steam's own Web API with a key you make yourself (free). The key stays on your PC. Powered by Steam. Steam is a trademark of Valve; Mega Hub + is not affiliated with or endorsed by Valve."),
        ("Take-down promise", "If you made Stremio, Trakt, an add-on or anything else used here and you do not want it used this way, message the owner on GitHub (jjrussellite28-art) and it will be removed right away."),
        ("Open-Meteo (CC BY 4.0)", "Weather data and city search. open-meteo.com"),
        ("SteamGridDB and IGDB", "Optional game pictures and descriptions, with your own keys. Pictures belong to their artists and owners."),
        ("RetroAchievements", "The New and Coming soon lists in News use the RetroAchievements Web API (retroachievements.org) with a key you make yourself in your RetroAchievements account (Settings › Keys). The key stays on your PC. Set information belongs to RetroAchievements and its developers. Not affiliated with or endorsed by RetroAchievements."),
        ("Emulators", "The Emulators page only starts emulators you installed yourself and opens each one's official website. They are made by their own teams (RetroArch and Libretro, DuckStation, PCSX2, RPCS3, Dolphin, Cemu, PPSSPP, MAME, ScummVM and the others listed in THIRD-PARTY.txt) under their own licences. No emulator code, games or BIOS files are included. The badges are our own pictures, not their official logos."),
        ("Trademarks", "Steam, Epic Games, GOG, Xbox, PlayStation, and Nintendo belong to their owners. Mega Hub + is not affiliated with them. It only reads your installed games and starts programs you installed."),
        ("Licence", "Mega Hub +'s own code is released under GPL-3.0."),
    };

    public CreditsView(AppSettings s, Action back, HintBar hints)
    {
        this.back = back;
        Background = Ui.B("#07111E");
        Children.Add(GameRowStyle.Atmosphere(null));
        var page = new StackPanel { Margin = new Thickness(64, 26, 64, 70), Spacing = 8 };
        page.Children.Add(GameRowStyle.Header(s.ShellMode, null));
        var title = Ui.Text("Credits", 30, true); title.Margin = new Thickness(0, 22, 0, 8);
        page.Children.Add(title);
        var list = new StackPanel { Spacing = 10 };
        foreach (var (h, b) in Items)
        {
            var sp = new StackPanel { Spacing = 4 };
            sp.Children.Add(Ui.Text(h, 18, true, "#69B8FF"));
            var t = Ui.Text(b, 16, false, "#E6FFFFFF"); t.TextWrapping = TextWrapping.Wrap; sp.Children.Add(t);
            list.Children.Add(new Border { Padding = new Thickness(18, 12), CornerRadius = new CornerRadius(12), Background = Ui.B("#CC101C30"), Child = sp, MaxWidth = 1500, HorizontalAlignment = HorizontalAlignment.Left });
        }
        scroll = new ScrollViewer { Content = list, MaxHeight = 470 };
        SizeChanged += (_, e) => scroll.MaxHeight = Math.Max(300, e.NewSize.Height - 190);
        page.Children.Add(scroll);
        Children.Add(page);
        hints.Set(("▲▼", "↑↓", "Scroll"), ("B", "Esc", "Back"));
    }

    public bool AtTop => scroll.Offset.Y <= 1;

    public void OnKey(Key key)
    {
        if (key == Key.Escape || key == Key.Back) back();
        else if (key == Key.Down) scroll.Offset = new Vector(0, scroll.Offset.Y + 90);
        else if (key == Key.Up) scroll.Offset = new Vector(0, Math.Max(0, scroll.Offset.Y - 90));
    }
}
