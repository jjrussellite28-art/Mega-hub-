# Mega Hub +: Build Status

## Beta 1.1 (Steam plugin, Stores tab, YouTube tab upgrades, SponsorBlock, upscaling toggle, graphics card choice)

Last updated: 2026-11-24. It builds and runs on the owner's Windows laptop.
Fixed along the way: Program.cs startup, and RollForward=LatestMajor so it runs on the installed .NET.

## Beta 0.1 release target

**Goal:** Get a usable Windows beta into the hands of a small group so they can try Mega Hub Plus, suggest improvements, and tell us whether they would use it again on their TV or PC.

- [ ] Finish the Windows Game Row and full game page. Verify that the library still works when artwork is missing.
- [ ] On a real Windows PC in App Mode, find an installed Steam game, open its details, launch it, exit it, and return to Mega Hub Plus. Repeat with a physical controller and verify that getting back to the Windows desktop is easy.
- [ ] Check the installer or release ZIP on a fresh Windows setup. Include short release notes with tested game stores, controls, known issues, and a way to send feedback.
- [ ] Ask testers where they got stuck, whether they would use it again, and what one change would make the biggest difference.

Media features and broader store integrations can follow after the first tester build. the owner decides when Beta 0.1 is ready to share.

## Built and TESTED (Claude, on the laptop)
- Builds and opens from "Run Mega Hub +.bat"
- Startup picker shows three looks, click picks one
- Console Row look opens, shows tiles, Play button, last-played panel
- Blades look opens (side panels, Recent Games, Library tiles, hints)
- Wide Home look opens (colored side tabs, wide featured tile, tall tiles, Library strip)
- Settings opens with S, switches look, switches tile shape, Esc goes back
- Left/Right arrows move the selection (checked in Wide Home)

- Settings > Power: Update and Uninstall buttons (placement is temporary, will move into columns later)
- Uninstall warning box shows and Cancel works (confirm NOT tried, on purpose)
- Settings are remembered between runs (look and tile shape came back after restart)

- Steam reading is written and runs without crashing; Settings > Games shows what it found

## Built but UNTESTED
- Steam game list, cover art and Play (steam://rungameid) - this laptop has no Steam installed, so it falls back to placeholder games
- Enter key launches the selected game
- Uninstall confirm: removes saved data; removes program files only for a real install, never a dev build
- Update button only shows "Not connected yet" until the project is on GitHub
- Picker keyboard (Left/Right + Enter)
- F11 fullscreen
- Left/Right in Console Row and Blades
- Tile shapes Wide and Short in every look (Poster checked in Wide Home only)

## Not matching the concept images yet
- Game tiles are color gradients, no cover art or background art
- No glow, glass or blur effects on the Blades panels
- Blades header and layout are rough (search box and title placement)
- No logo, no profile picture, no real icons on tabs or chips
- Sizes are fixed, not scaled to the window

## NOT built yet
- Gamepad/controller input (keyboard and mouse only)
- Real Update (needs GitHub) and a real installer for full uninstall
- Real game scanning (Steam, Epic, GOG) and cover art
- Profiles, Home button over a running game, Quit & switch to, status panel
- Media tab, Stremio-style add-ons, PC mode, emergency exit button
- Animations (tile grow, background crossfade, blade slide)

## Open question
- Settings opens with S or F2 for now. Where should the Settings button live?

## Update (controller + real games)
- Built, tested: placeholder games and last-played panel removed; only fully installed Steam games show (Lego Batman shows with cover art).
- Built, tested with keyboard: Settings navigation (Up/Down/Left/Right move focus, Enter presses, Esc backs out).
- Built, UNTESTED with a real controller: Xbox-style (XInput) support. D-pad/left stick = move, A = select/Play, B = back, Start = Settings. Controller is first-class, equal to keyboard and mouse.
- Not built yet: PlayStation/Switch pads, bumpers/triggers, X/Y actions, Home button, vibration, controller help bar on screen.
- Play/launch still untested.

## Pending: GitHub upload
- New empty repo: https://github.com/jjrussellite28-art/Mega-hub- (for Mega Hub + only).
- Not uploaded yet: laptop browser and this session are not signed in to GitHub. the owner will sign in later, then upload the project files (skip bin/ and obj/).
- License not chosen yet (leaning MIT; GPL-3.0 if forks must stay open).
- Controller support (Xbox/XInput) built but untested with a real controller.

## Tested (2026-11-25)
- Play / Enter launches Lego Batman through Steam. Works (Steam asked for a one-time permission first).
- Automatic Windows build on GitHub passes (artifact: MegaHubPlus-windows). Downloaded .exe not yet tested.
- Still untested with a real controller (Xbox-style via XInput).

## Tested (2026-11-25, installed copy)
- Installer (MegaHubPlus-Setup.exe from GitHub Releases, "latest") installs per-user to %LocalAppData%\Programs\MegaHubPlus and starts. Windows did not block the installed copy.
- New Console Row look (big game art background, glass bar, glowing tile) works.
- Settings: Mode section works. Shell mode goes full screen; App mode returns to a window. Quit button present.
- Not tested: controller hardware, Ctrl+Alt+Q / Back+Start hold exits, in-app Uninstall on the installed copy (should run the installer's uninstaller).
- Known: running straight from source (dotnet run) can be blocked by Windows Smart App Control. App is unsigned.

## Built since (2026-11-25), UNTESTED where noted
- Controller button hint bar (tested, keyboard keys). Controller glyphs untested.
- Real in-app Update from GitHub (tested).
- Real Shell mode: sets Mega Hub + as the sign-in shell (HKCU), Desktop mode switch, auto-restores desktop on exit/crash/uninstall. Warning panel tested; real sign-in as shell UNTESTED.
- PlayStation / Nintendo controllers via SDL, with matching button names. UNTESTED (no hardware).

## Later (the owner asked to save for later)
- Manual games: add any game/emulator by picking its .exe (retro and other launchers), plus extra Steam library folders. Button placement not chosen yet (Settings Games section, the ••• button on home, or both).
- Epic / GOG games, per-game controller screen, restyle Blades and Wide Home to match the concept images.
### IPTV backup servers (Media)

- Add a controller-friendly **Switch server** option under Media → IPTV → Settings. Save one primary address and optional provider-supplied backup addresses on the same IPTV profile when they share a login. If an address requires different credentials, save it as a separate profile.
- Start with manual switching. Validate the backup before making it active. When switching during playback, stop the current stream before opening another. If switching fails, keep the previous address selected and show the error.
- Reuse the saved login and keep favorites, recent channels, and settings on the IPTV profile. Test with a backup that uses different channel IDs. Match channels where possible and keep any unmatched favorites saved.

## Stability pass (2026-11-25)
- Built: safe start screen (after 2 failed starts), settings file repair, logs in %AppData%\MegaHubPlus\logs + "Copy log" button, controller unplug/replug handling, update download checks (size, Windows program, GitHub checksum), smoke test in the GitHub build (app must start and exit cleanly or no release).
- Tested on the laptop: Copy log, checked Update (restarts into the new build), GitHub smoke test passes.
- UNTESTED: safe start screen (needs two failed starts), broken-settings repair, controller unplug with real hardware.

## Wanted (from the owner, Playnite feature list, Nov 25) - not built yet
- Import popular libraries: Steam (done), Epic, GOG, Origin/EA, Battle.net, Ubisoft; also games that are not installed
- Emulation support (retro consoles, add any .exe/emulator)
- Themes / skins (full look changes)
- Extensions: add-ons and plugins (Add-ons & Plugins category exists; signing tool, Weather, News still to build)
- Fullscreen mode with full controller support (in progress)
- Playtime counter (any game, emulated too)
- Fast and light, portable (no install needed), safe and private (everything stored locally)
- Metadata from online (IGDB / SteamGridDB / Steam store): covers, wallpapers, descriptions, also for custom games
- Tabs (Media, Store, Friends) still only labels
- Wallpaper: wide art from online sources (Steam 1920x1080 or SteamGridDB, needs free key)

## Wanted (from the owner, CouchHUD-style look, Nov 25) - not built yet. Copy the look, use Mega Hub + name/logo, only real features
- First-run setup screens like his reference photos: step dots on top, big glowing cards (selected = cyan glow, "Current" badge), big title + one line under it, "Change it later: Settings > ..." note, round A / B / Y buttons and Exit setup at the bottom
  - Steps: Welcome + language (English only for now), tile shape, wallpaper style, App (Desktop) or Shell mode
  - Mode screen: App (alongside Windows) vs Shell (as a console) with short bullet lists
- After setup, restyle the whole app (home, Settings, bar) to match that look
- Bumpers: LB / RB switch tabs (show LB and RB badges at each end of the tab bar)
- Bottom button hints all clickable with the mouse/touch (A and B done; add Y = Menu, Power, and any new ones)
- Home like his photo: tab bar (Favorites, Games, Apps, Downloads, Browser, Settings), Continue playing with the game logo, big poster card, wallpaper behind, bell badge with a count, clock, A Open / Y Menu / Power hints

## Wanted (from the owner, CouchHUD-style Settings, Nov 25) - not built yet
- Settings look: tab bar stays on top (Settings underlined, LB / RB badges), categories with icons on the left (selected = cyan outline), right side rows are wide cards: bold title, one small description line under it, current value + arrow on the right
- A highlighted first card "Setup assistant" (run the setup again any time)
- Soft purple / pink glow over the dark blue background
- Pressing a row opens a popup panel over the blurred page (example: Mode with Shell and App option cards, chosen one lit cyan, each with an icon and a short description); A chooses, B closes
- Bottom hints on Settings: A Open, B Home (clickable)

## Wanted (from the owner, Playnite first-time setup, Nov 25) - not built yet
- A setup step "Library Integration": tick boxes for the stores to connect: Amazon, Battle.net, Epic Games Store, EA, GOG, itch.io, Steam, Ubisoft Connect, Xbox Game Pass / MS Store
- Text: "More integrations can be installed later from the Add-ons menu" (our Settings > Add-ons & Plugins)
- Next button at the bottom right
- Only Steam works today; the others need to be built one by one

## Wanted (from the owner, Playnite Add-ons screen + IGDB, Nov 25) - not built yet
- IGDB metadata source inside Mega Hub + (covers, wallpapers/artwork, descriptions, also for custom games). Needs a free Twitch developer Client ID + Secret (the owner makes the account; app gets a place to enter them in Settings)
- Add-ons & Plugins screen laid out like Playnite's Add-ons: Updates, Extensions settings (Libraries, Metadata Sources > IGDB), Installed and Browse, each split into Libraries / Metadata Sources / Generic / Themes (Desktop) / Themes (Fullscreen)

## Wanted (from the owner, Playnite game detail page, Nov 25) - not built yet
- Game page: opens from a game; big blurred game wallpaper behind, title, Play and More buttons, cover at the right
- Details list: Time Played, Recent Activity, Installation Folder, Install Size, Library, Platform, Genre, Developer, Publisher, Release Date, Features, Links
- Description text on the right
- Data: Steam store (store.steampowered.com/api/appdetails, no key needed: description, genres, developer, publisher, release date, features) plus local Steam files (folder, size); IGDB later for non-Steam games
- Build rule from the owner: finish and ship through CI and the Update button, no need to have his PC on while I work

## Controller icon pack (build: icons slice 1)
- Pack in src/Assets/pads/<Preset>/ (+ /Pressed) and src/Assets/app/ (settings, power, notification + Hover/Pressed), 128px, embedded as Avalonia resources.
- PadIcons.cs: 21 presets, auto-detect from pad name, Settings > Controller > Button icons (Automatic = plugged-in pad, keyboard when none).
- Hint bar shows the real pictures and lights the Pressed one when a key/button is used. Missing icon -> drawn badge.
- TODO: full controller diagram screen with live pressed inputs, app icons for top bar gear/bell, make missing icons in same style, APNG animations.
- IGDB add-on: optional, user pastes own Twitch Client ID/Secret (Settings > Add-ons). Untested on the laptop.
- Setup now has a "Want better game pictures?" step (Not now / Set up IGDB -> opens Settings > Add-ons). SteamGridDB still to build (paste-your-own-key, same way as IGDB).
- Built (untested unless noted): tabs+favorites (tested), settings pop-ups (tested), game folders + in-app folder browser (opens, tested), Epic/GOG scan + store switches + setup step, SteamGridDB (needs key), button test screen (keyboard tested), generic Back/Start/L3/R3 icons, weather chip (Settings > Add-ons > Weather city), News tab (RSS, default BBC).
- Still open: Steam achievements (needs Steam Web API key + public profile), plugin framework for Weather/News as real add-ons, CouchHUD-style restyle of the rest, check left window edge.

## Game Row layout (Nov 27) - built, NOT yet tested on the laptop
- Settings > Appearance > Home layout: Game Row (new default) or Dashboard (old, kept).
- GameRowLook (one row of 2:3 covers, title, 2 s delayed backdrop reveal via GameRowReveal), GameRowPage (Play / Settings / Info, background fit saved per game).
- Home looked right in the running app; opening a game crashed (bad colour code), fixed in 3be4bc2, not yet seen running.
- Needs a first look: game page, Settings panel (fit), Info panel, Y favorite, hover select, LB/RB (not used in this layout), backdrop crossfade.
- Not in Game Row yet: Media/Store/Friends/News tabs and the bell (still in Dashboard layout), "Choose background" manual art.

## Old MegaHub features moved in (Nov 30) — built, NOT tested on a PC yet
- Apps screen (X): your own myapps.json list (%AppData%\MegaHubPlus), Start menu apps, Web browser, YouTube.
- Settings › Power: Windows Settings, Task Manager, Lock, Sleep, Restart, Shut down, Sign out (press A twice), Windows desktop, Shortcut words.
- Top bar: Wi-Fi / Bluetooth / VPN icons (open the Windows pages).
- Shortcut words: type # + word + Enter (#home #apps #settings #codes #shell #update #shot #kill), custom words in settings.json (CustomCodes).
- Escape hatch: Ctrl+Alt+F12 toggles Windows desktop; Back+Start 3 s on the pad quits; Ctrl+Alt+Q quits.
- Colour themes, menu sounds, music from %AppData%\MegaHubPlus\music, screenshots (F10 or #shot, saved in Pictures\Mega Hub +).
- On-screen keyboard under the Settings text fields (pad: D-pad, A press, Y shift).
## Not moved (needs more than a port)
- Dropped by the owner (Nov 30): Kid mode, voice commands. Windows Security watch (only the quick scan was moved).

## Also built Nov 30 (untested)
- Built-in browser (Edge WebView2): Apps > Browser / YouTube, #web. Pad: left stick pointer, A click, B back, Y address with on-screen keyboard, LB/RB back/forward, D-pad scroll. Needs the WebView2 Runtime (normally already on Windows 10/11).
- Credits screen (Settings > Power > Credits, #credits) and CREDITS.md.
- Controller mouse (click both sticks), NordVPN connect/disconnect, Defender quick scan, emergency keys choice, second screen helper.

## UI handoff layouts (Nov 30) — built, NOT seen on a PC yet
- Settings › Appearance › Home layout: Library (rail, list, details) and Poster (big cover). Built from the two mockup PNGs, with real games only.
- Both: search (Y or click, on-screen keyboard), filters (X or pills: All games, Favorites, Steam, Epic, GOG, Added by you), favorites, Play, Game details page, Home goes to the Game Row.
- Left out because the app has no data for it: Recently played, Last played, Installed filter, sample games and mockup art.

## Idea saved (the owner, Nov 30) — NOT built yet
- Game Row wallpaper: show the whole picture (no cropping) and fill the leftover space with something that does not ruin the background (for example a soft blurred copy of the same picture behind it). Waiting for the owner to test the new build first.
- Settings > Developer test (new) shows the build number, commit and install time so you can tell if Update worked.

- Media tab (untested): tiles for YouTube, Twitch, Netflix, Disney+, Prime Video, Spotify, Pluto TV, Tubi (open in built-in browser) + "My files" (MP4/WebM/MP3 etc. from %AppData%\MegaHubPlus\media, Videos, Music; plays in the web engine).
- Media: Add a link tile, Movies / Shows (Cinemeta catalogue, search with Y), episode picker, streams from add-ons you add yourself (Stremio-style links), Add-ons manager. Untested.
- Media: Trakt (own Client ID/Secret, device sign-in, watchlist, watched, marks played titles watched). Video player (mpv bundled by CI): MKV etc., subtitles (Y cycle, L load file/link), audio track (Start), upscaling (X: Off / Sharp scaling / Anime4K CNN), seek/volume. Falls back to the web engine if mpv is missing. All untested.

## Media tab: NOT added (fix later)
- Own debrid sign-in (Real-Debrid/TorBox/AllDebrid). Add-ons set up with your debrid key hand back normal links; torrent-only results show a notice.
- Torrent streaming on the PC (not planned).
- Bundled add-ons or sources (none ship on purpose; you paste your own).
- Add-on catalogues and search beyond Cinemeta; add-on settings pages; "continue watching" resume point.
- Subtitle search/download (only your own file/link via L, plus subtitles inside the file).
- Real AI upscaling (Topaz/RTX Video). Have: sharp scaling and Anime4K (live GPU shaders). FSR shader file not found, skipped.
- Player: seek bar, on-screen controls, audio/subtitle pickers (cycle keys only), playlists.
- Trakt: scrobbling live progress, ratings, lists, posters come from metahub.
- Not run on a real PC yet: player embedding, controller keys while the video has focus.
- Media: Recent tiles (last 8 played; replay). Untested.
- Player: resumes where you stopped (mpv watch-later). Untested.
- Player: FSRCNNX upscaling mode (4 modes on X). Credits + THIRD-PARTY.txt updated. Untested.
- Media: Add-ons screen like Nuvio: Installed / Official / Community (X switches), ON/OFF toggle, badges STREAMS / SUBTITLES / LISTS / NEEDS DEBRID, Y removes. Subtitle add-ons feed the player automatically. WatchHub links open in the browser. Untested.
- Music tab (new tab "Music"): spinning disc, My music (Music folder + %AppData%\MegaHubPlus\music), YouTube Music search (audio only, via yt-dlp), More (YouTube Music site / Spotify / Pandora open in browser), keeps playing when you leave the screen (A play, X pause, LB/RB prev/next, Start stop). Untested.
- YouTube tab (new tab "YouTube"): search with Y, thumbnails, A watches in mpv, X cycles quality 720/1080/1440/2160. yt-dlp may break when YouTube changes; ToS risk noted in credits. Untested.
- Media > Connections: Real-Debrid and TorBox (API key) turn torrent streams from add-ons into playable links; Easynews login. AllDebrid/Premiumize/PikPak/WebDAV/Jellyfin listed as "Coming later". Untested, needs your accounts.
- Media > Easynews: search (Y) and play with your login. Written fresh (MegaWatch's AGPL code not copied); field names from Easynews's search reply are guessed and may need fixing once tried. Untested.
- Title page (Movies/Shows/Trakt open it): backdrop + logo, runtime/year/IMDb, description, genres, cast photos, Where to watch (WatchHub), seasons + episodes with pictures, Sources list with filter tabs (All / each add-on / Easynews+). Play (automatic) searches, prepares and starts the best source with a Search/Prepare/Start screen; Play (choose source) shows the list. X switches the mode, Y changes the automatic quality cap (720/1080/1440/2160). Easynews results appear in the list. Untested.
- Title page extras: "More like this" poster row (same genre), Pinned sources (LB/PageUp on a source row pins its provider to the top with a star), Easynews duplicate results removed. Untested.
- My tracker (Media tile): follow shows/movies from the title page (+ Track), watched episodes get a check mark, tracker lists them with posters. Poster cards got rounder corners and shadows. Untested.
- Tracker: Y imports your Trakt watched list (Debrify itself can't be read; if Debrify syncs to Trakt, shows come across). Untested.
- Connections: AllDebrid + Premiumize (cached only) play torrents like Real-Debrid/TorBox; WebDAV browser; Jellyfin/Emby library + episodes (play by direct stream); Live TV from an M3U link (search with Y); TMDB key -> "Studios and networks" row on title pages. Media tiles: Live TV, Jellyfin / Emby, WebDAV. Tracker is now "Continue watching" with Next: SxxExx (sorted first). YouTube tab loads trending. All untested.
- NOT possible / not built: Trakt scrobbling with live progress, TMDB as a full catalogue picker, Easynews subtitles, YouTube channel/playlist pages.
- YouTube: paste a channel/playlist link in the Y box to list its videos; it is saved at the top (★). Untested.
- Trakt scrobbling: player reports position every 8 s; Trakt hears start and stop with real progress (marks watched at ~80%). Needs a Trakt sign-in. Untested.
- Movies/Shows: X switches catalogue Cinemeta/TMDB (needs your TMDB key). Easynews plays now also load add-on subtitles (OpenSubtitles etc.). Untested.
- PikPak (experimental): email+password login the way rclone's MIT PikPak backend does; torrents are added to your PikPak, polled up to ~60 s, then played. Credits added. Untested, may break if PikPak changes things.
- Report a problem: Settings > Power and Settings > About both have "Report a problem". It saves MegaHubPlus-log.txt on the Desktop (secrets removed, plus which services are connected yes/no). Send it to Claude. No pop-up button, no controller button. Untested.
- "Send report to GitHub" (Settings > Power/About): opens a ready-made GitHub issue in the browser with the scrubbed log; user presses Submit (needs a GitHub login). Issues on this repo are PUBLIC. Untested.
- Developer tools switch (Settings > About): Hidden hides commit/installed-on/web-engine/Copy log/logs folder/settings folder/Send report to GitHub; "Report a problem" (saves file) always stays. Default Shown. Untested.
- Profiles: Settings > Power: Profile picker (switch restarts the app), New profile (fresh settings + opens Steam login screen), Link Steam account, Delete profile. Startup shows "Who is playing?" only when 2+ profiles. Steam closed/reopened through its own registry auto-login (passwords only typed into Steam). Epic/GOG/Xbox are NOT switched. Untested.
- Game stores: Xbox app (XboxGames folders), Ubisoft Connect (registry), EA app (registry) readers + Settings toggles; launched via their own links. Battle.net NOT built (no safe local list). Untested; readers may find nothing if the registry/folders differ.
- Home over a running game: hold View + Menu (Back + Start) on an Xbox-style pad for ~1 s from inside a game: Resume / Quit game / Quit and switch to... / Mega Hub + home. Shows Closing... Saving to cloud... Saved. The "saving" step is a short wait, not a real cloud check. Needs the game folder known (Steam/Epic/GOG/manual). Only XInput pads. Warning about online matches NOT built. Untested.
- Rockstar Games Launcher reader (registry) + toggle. Untested.
- Tabs list now has YouTube, Music and Discord (YouTube/Music had been missing from the list, so they were unreachable before). Discord tab opens discord.com/app in the built-in browser. Rich Presence not built (needs a Discord Application ID). Untested.
- Discord in the Home menu (View+Menu in a game): Open Discord (starts/brings the real app), Back to game, Mute/Deafen (presses Ctrl+Shift+M / Ctrl+Shift+D; user must set those global keybinds in Discord). No Discord tile in Apps yet. Untested.
- Control Center (PS5-style Home screen): hold View + Menu (Back + Start) on an Xbox pad from anywhere. Cards: Playing now / Quit game / Quit and switch (or Games / Media / News when no game), Discord. Icon bar: Home, Back to game, Discord, Back after Discord, Music play/pause, Volume (left/right, A mutes), Discord Mute, Deafen, Profile+settings, Power (opens Settings). Replaces the older Home menu. Not built: trophies card, notifications, controller-battery icon, big logo button (Guide) trigger. Untested.
- Control Center has a Mouse mode button (uses the existing Controller mouse; click both sticks to turn off). Controller navigation of the screen stays the default. Untested.
- Opening Discord from the Control Center turns Mouse mode on; Back to game / Resume turns it off. Untested.
- The View+Menu Home screen only opens from OTHER programs/games, not while Mega Hub + itself is in front (its own screens use their own buttons). Untested.
- Friends tab: Steam plugin (each person pastes their OWN free Steam Web API key; nothing shipped). Friends + what they play, X = my playtime, A on a game = achievements, Y = change/disconnect key. Needs public Steam friends/games. The auto-mouse for Discord was removed (manual mouse mode only). Untested.
- Discord is now a tile in Apps (real app if installed, else the website in the built-in browser); the Discord tab was removed. Quit game / Quit and switch ask "This will quit your game. Do you want to continue?" (press A twice). Untested.
- Plugins section in Settings › Add-ons & Plugins (Steam key/ID/disconnect, Discord note); setup page text updated. Untested.
- Stores tab (StoresScreen.cs): installed counts per store, Steam owned-but-not-installed (steam://install). Untested.
- Player: round upscaling light by clock; X flips upscaling on/off (U keyboard changes style). Untested.
- YouTube tab: subscription feed, History, Unsubscribe row (from FreeTube's ideas, own code). Untested.
- SponsorBlock skip in player (YouTube), setting in Add-ons & Plugins. Untested. YouTube plan in YOUTUBE_PLAN.md.
- Settings › Power: Graphics card for video (mpv --d3d11-adapter, name match unverified). Dev-only: Memory in use row. Untested.
- YouTube: Watch later (LB), search filter (RB), open on youtube.com (Start), import subscriptions (paste csv/json path in Y box), family-friendly + DeArrow toggles. Filter codes unverified. Untested.
- Player: seek bar + time under video, chapters on LB/RB (when video has chapters), position polled every 1 s. YouTube: Start opens comments (read only) with 'open on youtube.com' row. Untested.
- Player buffer capped (64 MiB ahead / 24 MiB back) for 8 GB PCs. Settings › Power: NVIDIA app shortcut (path guessed, falls back to nvidia.com). Untested.
- Plugins with your own keys: Xbox friends (OpenXBL) in Friends, itch.io owned games in Stores, Discord game status (Rich Presence, needs your Application ID). YouTube subscription groups (Feed: <group>). All untested; OpenXBL/itch field names unverified.
- Startup & Modes: 'Ask where to go at start' (shows the Tabs screen each start, off by default). Untested.
- Credits page now fills the screen (wide and tall); Discord credit text updated. Untested.

## Test list: Games row + YouTube modes (built, untested on a real PC)
Update first: Settings > Power > Update Mega Hub +, then restart. Use the controller.

1. Games row: no "Game actions" button under the title; Left/Right across 5+ games keeps it gone; A opens the actions; B returns to the same game; mouse click on a tile opens the actions.
2. YouTube Website (Tabs > YouTube): loads; Y types a search; stick+A clicks a video and it plays; B goes back a page; Start (≡) while playing stops the sound and lands on the same game on the Games row.
3. Guest Browse: no sign-in; Y pastes a link and it plays; A pauses/plays; Left/Right seek 10 s; B back to list (sound gone); Start = Home, same game; LB adds to Watch later, X removes.
4. Errors: paste a made-up 11-character id; an error shows and A offers "Open on YouTube" (nothing opens by itself).
5. Search fix: Y on Tabs > YouTube, type "batman", results appear.

Report back: pass/fail per number, a photo plus exact error text for fails, whether sound keeps playing after Start/B, whether Google sign-in works in YouTube Website. Optional: a YouTube Data API key (YtApiKey in settings.json) enables full search in Guest Browse.

## Game info from the free service (build after Dec 1)
- With NO IGDB key entered: game pictures and descriptions should still appear (from the free Worker). Wait a minute after first start.
- With your own key entered: it uses your key as before.
- Turn off the internet: games still show, plain backgrounds where nothing was saved, no error boxes.
- Check a game: Portal 2 should say Valve, not another game.
- With your own IGDB key entered: only your key is used, the free service is never asked.
- Settings: "Game info source" row. Starts on the free service. Enter your own Client ID and Secret, press the row: it switches to your key only and the free service is off. Press again to go back.

## New header, Tabs, game page (Dec 1)
- Every screen: blue banner. Click the logo = front page. Click the green plus = Tabs. Controller: press Up on the top row to enter the banner, Left/Right picks logo or plus, A opens, Down/B leaves. Works on the Game Row, Tabs, Apps and list screens. Not yet on Media home, web screens, Settings, player.
- Tabs: Home and Apps first, two shelves (5 + 4). Home goes to the front page, Apps opens your apps.
- Game page: no Back to games button (B goes back), Info shows by itself, picture fills the screen, Trailer button plus auto start after about 10 s (needs the free service or your key to know the trailer). Trailer plays in the picture area on the right, keeps going while you press buttons, stops when you leave. Some videos may refuse to play inside another app.
- Trailer: press the Trailer button again to close it (also closes by itself if it cannot play). Official YouTube Website now uses the whole window (no title bar). Trailer should no longer show error 153.
- YouTube tab now opens the official YouTube site straight away, whole window, locked to YouTube/Google addresses. Guest Browse is removed. TEST: sign in with your Premium account once; check it stays signed in after restart. Exit: Start (≡), B steps back through pages then leaves, Alt+Home.
- Controller mouse: sticks no longer also press Left/Right (no more tick sound while moving), bigger dead zone against drift, pointer only moves when Mega Hub + is in front. Test in the YouTube screen: left stick moves, A clicks, right stick scrolls, click both sticks to turn the mouse on or off.
- Controller mouse stays inside the Mega Hub + window (cannot reach the second monitor). Turning the mouse off, leaving the app, or quitting frees it. Check: with two monitors, push the stick toward the other screen.
- Controller mouse ON: the pointer jumps to the middle of the Mega Hub + window and stays inside it. Controller mouse OFF: your real mouse moves freely, also onto the other monitor.
- Leaving YouTube (and other locked sites) from the keyboard: Alt+1 (easy), Alt+Home, or Browser Home key; controller Start. The hint bar shows Alt+1 Home. Bare number keys are not used because they would be typed into search boxes.
- Locked web screens show "Leave: Alt+1 or Start" in the corner of the page for about 4 seconds the first time a page loads.
- Game Row header: Wi-Fi, Bluetooth and settings buttons are reachable with the controller (Up to the banner, then Left/Right). The globe (VPN) button is gone. They still open the Windows Wi-Fi/Bluetooth pages (may not work in shell mode, see the in-app Wi-Fi/Bluetooth idea).
- Up-to-banner (controller) now also on: game page, Media list, News, Music, Credits, Codes. Still missing: Settings, Media home, web screens, player.

## Overlay (note 67) - built, untested
- Guide/PS button (or hold LB+RB+Start 1 s) opens the bar from a game, movie or web screen.
- Screen dims; game pauses and resumes on close (also after exit/crash, max 10 min).
- Resume, Home, Switch, Volume (Up/Down), Wi-Fi, Mouse, Settings, Close game (A twice).
- Needs Windows Game Bar controller shortcut turned off. Setup text for this still to add.

## Settings fixes (notes 45, 56-59) + focus/mouse/game-exit/setup step - built, untested
- Settings: NordVPN rows gone; messages show in a bar under the list (always visible) and clear when you change section.
- Settings: a click keeps your place in the list (no jump to top); the chosen row is kept in view; mouse wheel scrolls with a soft tick.
- Leaving YouTube: controller works again without a mouse click.
- Controller mouse: no more upward creep.
- Quitting a game started by Mega Hub +: comes back to the front on the home screen.
- Setup has a new "Guide button menu" step (Game Bar and Steam settings to turn off).
- Settings > Power/Tools list: new switch "Guide button bar: pause the game" (On/Off).

## Lockdown switch + exclusive full-screen (notes 71, 73) - built, untested
- Settings > Power list: "Shell mode: lock Windows key and Alt+Tab" (On/Off, default On).
- Settings: "Guide button bar: minimize full-screen games" (On/Off, default On). When Windows reports a true exclusive full-screen game, the game is minimized, then paused, while the bar is open; Resume brings it back. Home/Settings/Switch/Close game leave it minimized.

## Web apps on the Apps shelf (notes 62/63) - built, untested
- Apps: YouTube (locked, full window), Tubi, Pluto TV, Twitch (each locked to its own site, whole window, exit with Alt+1 / Alt+Home / Browser Home / Start), DuckDuckGo (open browser).
- Placement chosen by me (Apps shelf); tell me if you want them on a Tabs card or in Media instead.
- Ad frames or sign-in pages on other sites may be blocked by the lock; if a video will not play, tell me which site and I will widen the allowed list.

## Setup: game info choice (notes 52/53) - built, untested
- First-run setup step "Game info and pictures": Free built-in service (default) or My own free key (recommended; opens Add-ons & Plugins when setup ends). Placed as a setup step by me; tell me if you want it elsewhere.

## Home page of apps (note 60) - built, untested
- Tabs > Home now opens "Home": only apps you added (empty at first, with a short message). The logo still goes to the front page.
- In Apps, press Y on an app to add it to Home; press Y on Home to remove it. No games on it.
- I chose "Tabs > Home shelf" as the place. Side tabs / favourite-games filter not built yet.

## Wi-Fi inside the app (note 64) - built, untested
- The Wi-Fi header icon and the Guide bar's Wi-Fi button open an in-app list: A connects (saved networks directly; new ones ask for the password with the on-screen keyboard); X looks again; B back.
- Uses Windows' netsh, so it needs Windows in English to read the list. The password is written to a temp file only for a moment and deleted.
- Bluetooth still opens Windows Settings (in-app pairing not built).

## Settings reorganised - built, untested
- New sections: Look, Games, Controller, Startup & Modes, Accounts & Add-ons, Update & Help, Power & PC (I added Power & PC for Lock/Sleep/Restart/Windows Settings so nothing is lost).
- Nothing removed; rows only moved. Duplicate "Update" / "Report a problem" rows are now shown once (in Update & Help).
- Please click through every section and tell me anything that is missing or in the wrong place.

## Hidden keys (note 18, part) - built, untested
- Settings key fields (Steam key, Xbox key, itch.io key, SteamGridDB key, IGDB Secret) now show dots; the on-screen keyboard has a Show button to reveal for a moment.
- Other places with keys (Jellyfin, WebDAV, Easynews, Connections) not done yet.
- Notes 24 (search) and 42 (Games row background delay) were already fixed in the code.

## Hide pointer with controller (note 15) - built, untested
- The mouse pointer hides when you press a controller button (not while controller-mouse is on) and returns when you move the real mouse. Over a web page the pointer may still show.

## Music search bar + keyboard Paste (notes 23, 21 part) - built, untested
- Music tab: a search bar is always visible at the top (press Y or click). 
- On-screen keyboard: new Paste button (pastes from the Windows clipboard, one line). Copy and the controller shortcut map are not built.

## Music rows: artist, official, picture (note 22) - built, untested
- YouTube Music results show a picture, "by <artist>", "official" for artist/Topic/VEVO channels, and a tag for remix / cover / live / karaoke / edit (guessed from the title; can be wrong).

## Backgrounds prefer the IGDB picture (full screen) - built, untested
- Games screens now use the wide IGDB picture first (fills the screen), then SteamGridDB, then the Steam hero. Size is still changeable: Settings > Look > Wallpaper (Fill / Crop / Whole / Cover) and the per-game fit on the game page.

## Record player on the Music screen - built, untested
- The old spinning disc is replaced by the animated record player (navy/bronze body, multicolour label, tonearm, light, Playing/Paused/Stopped pill, cyan progress bar). Follows real playback: play = spin + needle down + light on; pause = needle lifts, disc eases to a stop; resume continues; stop or end = arm returns to rest.
- Controls unchanged (A play, X pause, S stop, LB/RB prev/next, Y search).
- The Music screen's left column is wider (560); check the song list on the right still fits at 1280 wide. Drawn in code so it may need tuning after you see it.

## New Settings look (from the agreed picture) - built, untested
- Blue Mega Hub + banner on top (logo = home, controller Up reaches it). Ten sections on the left: Profile, Look & Screens, Games, Sound & Music, Controller, Accounts & Add-ons, Network, Startup & Modes, Update & Help, Power. LB / RB switch section.
- Right side is a card with a title, a short line of help, gold group headings (SCREENS, COLOURS, GAMES, BUTTONS...) and bigger, easier-to-read rows. Messages stay in the bar under the list.
- Network is new: Wi-Fi (in-app), Bluetooth (Windows page), Windows network settings.
- Every old row is still there, only moved. Please click through all ten sections with the controller and tell me anything missing or not working.

## Settings, second pass (phone-style) - built, untested
- Seven sections instead of ten: Look & Screens (incl. Graphics, Sound, Music), Games, Controller, Accounts & Add-ons, Startup & Modes (incl. Profiles), Update & Help, Network & Power. "Developer options" appears as an eighth only when developer mode is on.
- Rows are grouped in rounded cards under headings with thin dividers, like phone settings.

## Hidden blue banner on the Games screen - built, untested
- The blue banner is hidden by default on the Games screen; LB shows it for 10 seconds (it stays while the controller is on it; the mouse at the top edge shows it too). RB opens Tabs now.
- Settings > Look & Screens > Top banner: "Show with LB" or "Always show".
- The space at the top stays reserved so nothing jumps. Other screens still show their banner.

## Game Stream, step one (note 83) - built, UNTESTED, never run against real Sunshine
- Apps > Game Stream: shows whether Sunshine is installed; "Install Sunshine" asks first, downloads the official MSI from github.com/LizardByte/Sunshine releases, opens the Windows installer (needs the Windows permission prompt: mouse/keyboard once).
- "Set username and password" uses `sunshine.exe --creds` (NOT in Sunshine's docs; may not work) with a fallback button that opens Sunshine's web page once.
- "Check again" asks whether Sunshine's local web page answers.
- Sunshine & Moonlight credited. Step two (Sunshine settings screens, pairing PIN box) not built.

## Controller fixes (2026-12-02) - built, UNTESTED
- Left stick now moves Up/Down too (before: only Left/Right, so it could not reach the top tabs; PlayStation/Nintendo pads still only Left/Right on the stick, D-pad works).
- Controller mouse rebuilt: relative moves like a real mouse (no reading the pointer position back), round dead zone, stick mostly sideways moves only sideways. Test: hold the stick sideways, pointer must not creep up; release, it must stop.

## Logo (2026-12-02) - built, UNTESTED
- Logo + "Mega Hub" now sit in one softly outlined button (looks clickable; the green plus opens Tabs). Clicking or pressing A on it goes to the FIRST page (first tab, first item), not the last tab you were on. Same for Home in the Guide overlay.

## Settings confirmation popup (note 100) - built, UNTESTED
- Settings > Startup & Modes > Shell mode, and Settings > Update & Help > Uninstall: now open a centered popup (Cancel preselected) instead of replacing the list. Left/Right choose, A confirms, B cancels, mouse works.
- Still old style: Sleep / Restart / Shut down / Sign out / Delete profile ("Press A again").

## Settings: one popup for every "are you sure" + clearer Steam names (2026-12-02) - built, UNTESTED
- Sleep, Restart, Shut down, Sign out, Delete this profile, Shell mode and Uninstall all open the same centered popup (Cancel preselected; Left/Right, A, B). No more "Press A twice".
- Steam rows renamed so they are not confusing: "Steam library" (Games: show Steam games), "Steam web key (friends, playtime, achievements)" and "Steam account ID" (Accounts), "Link profile to the signed-in Steam account" (Startup & Modes > Profiles). Checked: no row label appears in two sections.

## Settings on a small window (2026-12-02) - built, UNTESTED
- The section title and its grey help line stay fixed at the top of the right card; only the rows scroll (screenshot showed the title cut off in a short window). Messages stay fixed at the bottom.

## Flicker + lost controller fixes (2026-12-02) - built, UNTESTED
- Settings: moving Up/Down in a list only moves the highlight now (the whole screen is no longer rebuilt on every press), so no flicker and no jump. (Changing section or pressing a row still rebuilds.)
- Controller on the banner: pressing Up shows the hidden banner at once (it fades in, and out) and only a banner that is really on screen can take the controller; a leftover banner from an old screen can no longer swallow Up. Test: on Games and on Home, press Up: you must always see where the controller is.

## Hold to keep going (2026-12-02) - built, UNTESTED
- Holding a D-pad direction now repeats (after 0.35 s, then about 11 per second), so you can hold Down to run down a list. The left stick already did this. Test it in Settings and the Games row. (Mouse-wheel idea dropped.)

## Game start fix, Steam (note 97) - built, UNTESTED
- Play on a Steam game: if Steam is not running it is started first and given a few seconds, then the game is started; the game page shows what is happening ("Starting Steam first...", "Starting X...", after 16 s "still starting, Steam may be setting it up", after 40 s "Steam may be waiting for you", after 60 s "did not open, press Play to try again") and "Playing X" when it opens. Everything is written to the log (Settings > Update & Help > Report a problem).
- Only the game page (Game Row look) shows these messages; other looks still use the old "Starting..." only.
- Not fixed: a Steam window (first-run setup, login) on another screen still needs a click; the message tells you.

## Setup assistant text pass (built, untested)
- Bigger text on all setup pages, wider cards, correct "Accounts & Add-ons" name (also in Steam/Stores hints).
- Guide button page is now three cards (Windows Game Bar, Steam, Hold LB+RB+Start); Game info page has fuller explanations.

## One copy only (tested on the PC: second start opened no extra window)
- Starting Mega Hub + a second time now brings the first window forward instead of opening another (waits 4 s so an update restart still works). Test: open it from the desktop icon while it runs; update via Settings still restarts fine.

## Game page: Quit game + Playing + small-window fix (built, untested)
- "Quit game" button appears next to Play only while the game runs (closes it, saves to cloud); "Playing <game>" message shows once it is running; Last played refreshes the next time the page opens.
- The text area on the game page scrolls, so the info panel no longer covers the cover and store badge in a small window.

## Tabs, Friends, News button (tested on the PC)
- Tabs screen: 5 cards per row at TV width, arrow keys now match the cards (Down from Games goes to the card below it).
- Friends: the Connect Steam card text fits ("Press A to add your key").
- News tab: "Y Change news source" button shows once a source is set (built, not seen on screen yet because no feed was added).

## Buttons, Home, X (built, untested - all builds green)
- Hint bar: every button now has one consistent look (Xbox colours with glow, PlayStation symbols, Nintendo letters, or key caps when no pad); no more mix of coloured/keyboard/blank. Pressed = goes dark.
- Games screen: removed the LB Banner / RB Tabs / X Apps hints; X no longer opens Apps.
- Home page: X opens the full app list to choose what lives on Home (Y removes); Apps tab removed from the Tabs screen; on the picker X adds/removes.
- Favorites move to the front (tested, works).
- Not built yet: sort/filter (A to Z, series order, favorites only) on a controller button; controller battery (note 115).

## Controller battery (built, untested on PC)
- Reads the level the pad reports (empty/low/medium/full), shows battery bars in every in-app banner and in the in-game bar; shows the real battery step as bars (no guessed percent); bolt only when plugged in or the level rises.
- Pop-up notices (also over games that are windowed/borderless): connected, plugged in, charging, low, almost empty, disconnected/asleep.
- Not possible: exact percent (Xbox/SDL give 4 levels only); exclusive full-screen games hide pop-ups.

## Laptop battery (built, untested)
- Banner + in-game bar show the laptop battery % and a bolt when charging; hides itself automatically on a desktop PC (no setup choice needed).

## Devices chip in banner (tested on PC: laptop %, wired keyboard, wired mouse show on hover; controller not tested - none plugged in)
- Banner shows only symbols (laptop, controller, keyboard, mouse). Hover (or A when focused with the controller) opens a list: laptop %, controller bars, keyboard/mouse wired or Bluetooth. Bluetooth battery shows "unavailable" (Windows rarely reports it). Device names are generic for now.

## Games wallpaper + focus (tested on PC: works)
- Game picture now fills the whole screen by default. After ~3 s on one game the other covers fade away and only that game's picture and cover stay (PS5 style); any key or mouse move brings the row back.

## Wallpaper fit, logo, badge (tested on PC: works; overlay freeze untested)
- Game picture is never cut: if it is not the screen's shape the whole picture shows over a blurred copy of itself.
- Selected game shows its logo picture (title text only when no logo exists) and a STEAM / EPIC badge; covers bigger, selected one larger.
- Guide-button bar now freezes every process of the app in front (multi-process apps too). Note: the bar opens on the screen of whichever window is in front.

## Notification bell (shows in banner on PC, count 0; ding + list untested)
- Bell with a count in every banner; blue when unread, plays a ding when something arrives; hover or A shows the list. Battery notices (connected, plugged in, low, asleep) go into it.

## Game page: Favorite button, Wallpaper search (built, untested)
- Game page buttons: Play, ★ Favorite (Y or F also), Quit game (when running), Wallpaper, Info, Trailer. Wallpaper panel: fit choice + search of SteamGridDB wallpapers for that game (needs your SteamGridDB key); A picks one and it is saved for that game.
- Banner on the Games row hides again after 10 s idle (it stayed up when the controller had entered it).
- Picture fill: blurred fill brighter, soft seam; covers have room so the big one is not clipped.
- Store logo next to STEAM: I will not draw the Steam logo myself. Put the official steam.png / epic.png into %APPDATA%\MegaHubPlus\store-icons and the badge shows it.

## Sort button, running check, game page logo (built, untested)
- Games row: X cycles favorites first / A to Z / series order (by series name, then release date from saved Steam details, then number) / favorites only. The heading shows which one is on; the hint bar shows "X Sort".
- Game running check: if Windows hides a game's path (protected / administrator), it now also matches by the game's program names; a log line "game running check" says what it saw.
- Game page: logo picture + STEAM/EPIC badge replace the plain title when a logo exists.

## Sharp 16:9 wallpapers (built, untested)
- For each Steam game the app fetches a true 16:9 Steam screenshot first, then IGDB art (IGDB art is often an ultra-wide strip) once and uses it as the Games wallpaper, so the screen is filled with no bars or cropping. It appears after the first visit while it downloads (repaints when ready). A wallpaper you pick yourself still wins.

## Pictures panel on the game page (built, untested)
- Game page "Pictures" button: Search wallpapers / Search posters (SteamGridDB, needs your key), Other name (type any name with the on-screen keyboard, for games the database does not recognise), My wallpaper file / My poster file (Windows file picker, mouse or keyboard), Back to automatic. Picks are saved per game and win over the automatic pictures; automatic = best 16:9 wallpaper + the store poster.
- Not done: listing IGDB pictures to choose from (IGDB art is only used automatically).

## Screens (built, untested)
- Settings > Screens: auto-detected screens, Couch/PC mode, screen per mode, Identify, Bring here, keep-or-undo (15 s), lock switch. Old duplicate rows moved here.
- Mega Mobile: Screens tab (mode, screens, identify, bring here, keep/undo).
- Not done: PIN (lock asks to confirm instead), Hz/refresh shown.

## Built 2026-12-04, all UNTESTED on the user's PC (hand over when he says "I'm done")
- Pad keyboard (Steam-style, full width, pad-navigated: D-pad/stick move, A type, X backspace, Y space, LB shift, RB symbols, Start Enter, B close). Opens by itself on Mega Hub + text boxes; in Windows apps A opens it only when the pointer is a text cursor.
- Pad mouse: RT = click, LT = options bar (Double click, Click+hold, Right click, Scroll, Back, Close, Switch, Start, Desktop, Vol). Slow-mouse feel and drift fix unchanged. X no longer opens the keyboard.
- Settings > Controller + setup step: "Stop Windows' white button box" (registry value, admin prompt, uninstaller restores it).
- Games upscaling row (NVIDIA panel), Magpie and DLSS Swapper shelf apps, app shelf, Stremio Community tile, Guide back-out, Shell-mode hold, lock, Sunshine pick, Private browser.
- Emulators tab (Tabs > Emulators): 36 badges + Libretro; Installed / Get it / Install it yourself; A opens or opens the official site; X downloads zip builds from official GitHub releases (12 emulators). Credits added.
- Games: game files in added game folders (PS1/PS2/PSP/Wii/GameCube/Xbox/Wii U/Dreamcast by folder name for disc images; NES/SNES/GB/GBA/DS/N64 by ending) show as games grouped by system and open in their emulator.
- News: optional RetroAchievements "New set" / "Coming soon" list (own API key in Settings; field names unverified against the real service).
- Settings > Controller: "Pad buttons" page (B, X, Y, Menu, View jobs; swap so no two share a job) and "Controls practice" (also after setup, once). Game page: "Mods" button opens a dedicated Mods screen (Nexus Mods link, Steam Workshop link, install a zip from Downloads with backup + one-button undo; refuses games with online anti-cheat).
- Files tab (Tabs > Files): controller-first file browser (Downloads first, places rail, A open, B up, LB/RB places, X recycle bin twice, Y in Explorer, Start sort). Risky files (.exe etc.) need A twice.
- VR tab (Tabs > VR): SteamVR, Meta Quest Link, Virtual Desktop, ALVR tiles (start if installed, else official page). Detection untested.
- Not done: system rows/headers on the Games screen, the Pictures panel layout fix (waiting to hear what exactly bothers the user).
- VR overlay (VR tab, first tile "Mega Hub + in VR"): UNTESTED, needs SteamVR + headset. Window image via PrintWindow, laser = mouse.
- Fix game button on the game page (Verify files, Run as administrator on/off, Open game folder, Reinstall): UNTESTED.
- Remote tab: Upscale the stream (Magpie, optional download) + Stop upscaling; Guide menu shows Stop upscaling while Magpie runs: UNTESTED.
- Achievements tab (Tabs > Achievements): exophase.com inside the built-in browser: UNTESTED. Native Steam/RetroAchievements search not built.
- Start picker: every start shows the Couch / PC picker on the TV screen (Settings: "Couch / PC picker at start"; Couch = full screen on TV, PC = normal window on the laptop screen): UNTESTED.
- App mode fills the screen (no title bar/taskbar; Settings: "App fills the screen", default on): UNTESTED. Takes effect after a restart.
- Settings: help line under rows (Screens page done; other pages still to do one by one), green section labels, roomier rows: UNTESTED.
- Start on the TV screen again (was lost when the picker was removed): BUILT, UNTESTED. Opens on the screen picked for Couch mode in Settings > Screens.
- Mode pill in the top bar is pressable: App Desktop Mode (full screen) <-> App Window Mode (normal window); Settings row renamed the same: BUILT, UNTESTED.
