# Notes (Mega Hub +)

## Graphics cards for upscaling: rough guide, lowest to best
These are rough estimates, not measurements. Test on real PCs and fix the table.

| Tier | Example cards | Upscaling in our player |
|---|---|---|
| 1. Basic | Intel UHD, older integrated graphics | Sharp only (light). Smart styles will stutter. |
| 2. Entry | Intel Iris Xe, AMD Radeon 680M/780M integrated, GTX 1050 | Sharp is fine. Smart for movies (FSRCNNX) may work at 1080p. |
| 3. Mid | GTX 1650 / 1660, RX 6500 XT, Intel Arc A380, RTX 3050 / 4050 laptop | Smart for movies works. Anime4K (medium) may work. |
| 4. Good | RTX 3060 / 4060, RX 6600 / 7600, Arc A750 | Smart for movies and Anime4K work at 1080p and 1440p. |
| 5. Strong | RTX 3070 / 4070, RX 6800 / 7800 | Anime4K (heavy) works, even toward 4K. |
| 6. Top | RTX 4080 / 4090, RX 7900 | Everything, including 4K, with room to spare. |

Other notes
- RTX Video Super Resolution (NVIDIA app, browser video only) needs an RTX card (20-series or newer).
- DLSS (games) needs an RTX card. FSR works on most cards.
- Laptops with two graphics cards: pick the stronger one in Settings › Power › Graphics card for video.
- Target: Mega Hub + should run well on an 8 GB RAM PC.

## Laptops and handhelds (rough guide, lowest to best)
Mega Hub + is Windows only. Handhelds that run Windows work. A Steam Deck runs SteamOS (Linux) by default, so it can only run Mega Hub + if Windows is installed on it.

| Tier | Examples | Upscaling in our player |
|---|---|---|
| Basic | Intel UHD / Iris Xe laptops | Sharp only. |
| Entry handheld | Steam Deck (with Windows), AMD Radeon 680M laptops | Sharp. Smart for movies may work at 1080p. |
| Mid handheld | ROG Ally, Legion Go (Radeon 780M class), Intel Core Ultra (Arc graphics) | Smart for movies works. Anime4K (medium) may work. |
| Strong integrated | AMD Ryzen AI Max (Strix Halo) | Roughly a mid laptop graphics card. Most styles work. |
| Laptop graphics cards | RTX 4050 / 4060 / 4070 / 4080 / 4090 Laptop | Better than integrated. A laptop card with the same name as a desktop card is weaker than the desktop one. |

AMD: Radeon cards and Ryzen processors with Radeon graphics use AMD's own driver app (AMD Software: Adrenalin). Updates and upscaling (FSR, "Radeon Super Resolution") are set there, like the NVIDIA app for NVIDIA cards. NVIDIA's browser-video upscaling (RTX Video Super Resolution) is NVIDIA only.

## Idea (not built yet): logo menu and section pages
- The M+ Mega Hub + logo becomes a section switcher. Click it to pick a section (Games, Media, YouTube, Friends, Stores, News, Music). The person chooses which sections show, in Settings.
- Double-press the logo to go to Home. The first press opens the menu at once, a second press right after goes Home. The menu also has a "Home" row at the top so a controller can reach it easily.
- Home is an Apps-style page with random apps and shortcuts. Games shows only games. Media shows only media. YouTube shows only YouTube, and so on.
- Open question: replace the Tabs screen (LB) with the logo menu, or keep both.
- Open question: an optional "ask me which mode each time I start" screen, like the one in the old Mega Hub fork.

## Feedback list (nothing here gets built until the owner says "build")
Rule: I do not build or change the app until the owner says build. Every item is placed where the owner says, not where I guess.
1. Keep the owner's real name out of the repo. Use the GitHub username (jjrussellite28-art) or the Reddit username. Files that still have it: CREDITS.md, THIRD-PARTY.txt, BUILD_STATUS.md, src/CreditsView.cs, docs/old-megahub. Waiting for a yes before changing them.
2. Logo menu and section pages (see the idea above): decide where it lives and what replaces the Tabs screen.
3. Posters: the 4:3 and 16:9 shapes seem stuck and the pictures cannot be moved (Playnite can). Need to see it and agree on how it should work.
4. Credits screen should be widescreen (a first version is already pushed: wider and taller). Check it.
5. Animation speed setting: may not be needed. Decide later. Do not add 45 / 60 yet.
6. Placement review: go through the things added this stretch and ask where each belongs (Plugins rows in Settings, Stores tab, YouTube keys such as LB / RB / Start, Ask where to go at start, graphics card row, NVIDIA app row).
7. "Ask where to go at start": check that it is what the owner meant.
8. Still to test: everything in BUILD_STATUS.md under Beta 1.1.
9. Update feedback: when Update is pressed, show a yellow status line right next to the Update row (like "Downloading...", "Installing...", "Done, restarting") so the screen does not scroll up and the owner can tell whether it is working. Ask where exactly the line should sit.
10. Tabs screen layout is broken (photo): the Music card text spills outside its box, cards sit in odd columns and the Media card is cut off on the right. Cards should have one fixed width, text should wrap or trim inside, and every tab must be reachable on screen.
11. Web browser (Tubi test): the mouse makes a noise every time it moves, and sometimes the pointer sticks and runs up the screen by itself so it cannot be stopped. Needs fixing. Find out first whether it is the controller mouse mode or a real mouse, and whether the sound is ours (menu sounds) or Windows.
12. Web browser: the owner likes how clean it is and that the mouse works on pages. The "Tubi is better on the app" bar is Tubi's own website banner, not ours.
13. Shell mode: check that the browser goes full screen with no top bar, and that no Windows taskbar shows. The shell taskbar replacement ("Mega Couch") still has to be made.
14. Windows Xbox Game Bar pops up over Mega Hub + (photo: "Launch a game with controller" tip). Add a setup step and a Settings row to turn it off (the Xbox button opening Game Bar, plus the Game Bar itself) so it does not cover our own controller menu. It changes a Windows setting, so it must ask first and be reversible. Ask where it goes.
15. Hide the mouse pointer while the controller is being used, and show it again as soon as the mouse moves.
16. The button hints at the bottom (A Open, X Remove link, B Back) look good to the owner, but the button badges are rounded squares. Real controller buttons are round, so decide whether to make them circles.
17. Connections / plugin keys: make signing in easy. Where a service has a sign-in with a short code or PIN (Real-Debrid, AllDebrid, Trakt as I believe), use it: the app shows a link and a short code, the person approves on the website, and the app gets the key by itself. Where a service only gives a key (TorBox, TMDB, Steam, itch.io, OpenXBL), add a button that opens the exact page in the built-in browser, plus a "Paste from clipboard" button so nobody types a long key. Check each service first.
    17b. Every Connections entry gets an "Open the website" button that opens its sign-up or key page in the built-in browser (Real-Debrid, TorBox, AllDebrid, Premiumize, Easynews, TMDB, Trakt...). Jellyfin is your own server, so it only needs its address. Live TV (IPTV) needs the playlist link from the provider, which the owner does not have yet, so it cannot be tested for now.
18. Privacy: keys, passwords and passcodes typed on the on-screen keyboard must be hidden by default (dots). Add a "Show" button on the keyboard to reveal them for a moment. Applies to every key / password / token field in the app (Connections, Settings plugins, Jellyfin, WebDAV, Easynews).
19. Media home should look like Debrify (the owner named Debrify as the reference): poster rows such as Continue watching, Popular movies, Popular shows, then the services below, with a search. Today it is a menu of plain tiles with empty blue icons. Agree the layout with the owner first, and show only features that exist.
20. Media tiles were placed by me, not the owner. Spotify belongs in the Music tab, not Media. Also check YouTube (it has its own tab), Twitch, Netflix, Disney+, Prime Video, Pluto TV, Tubi: ask which go where. Media should hold only media.
21. On-screen keyboard: keep the look. Add Paste and Copy buttons. Add controller shortcuts like the PlayStation and Xbox keyboards: X = Delete (backspace), Y = Space, LB / RB or a stick press = Shift, Start = Done, B = Cancel. Agree the exact button map with the owner first.
22. Music tab (YouTube Music list): show who made each song ("by <artist>") under the title, plus a picture (album art or video thumbnail) on each row so it is not bland. Mark official versions (artist / Topic channels) and label remixes, covers and fan-made ones so the original is easy to find. Check what yt-dlp gives (artist, channel, uploader) first.
23. Music tab has no visible search bar (search only appears when Y is pressed, and the owner cannot see it). Add a search bar that is always visible at the top. More generally the owner finds the UI in several screens bland or hard to read: do a full pass screen by screen (Music, Media, Tabs, Settings) with the owner, using his pictures as the reference, and build nothing until each screen is agreed.
24. BUG, search does nothing (Movies, Shows, YouTube, Music...). Cause found in src/PickView.cs line ~149: pressing Y opens the search box with an empty do-nothing callback, so when Done is pressed the app runs that callback and never calls the real search. Fix is one line: pass null instead of the empty callback so Done runs onSearch. Waiting for the owner to say build.
25. Video player (YouTube) looks bad (photo): it does not cover the whole screen; the bottom bar (seek bar, time, button hints) is cut off and sits behind the Windows taskbar; the hints look clear and do not line up with the video. Needs: true full screen, one clean control bar at the bottom with play / pause, back and forward 10 s, previous / next, volume, speed, subtitles, audio, chapters and upscaling circle, and a bar that fades away after a few seconds. Crack down on the YouTube look as a whole with the owner. The white frame around that video is part of the video itself, not ours.
26. Title page (Spider-Man test): the owner likes it. Problems: the poster looks cut off, cast circles are empty (no photos), "Where to watch" and "Sources" are empty. Sources stay empty until add-ons are added in Media > Add-ons and a debrid account is connected, so the page should say that ("No sources yet. Add an add-on in Add-ons") instead of an empty gap. Idea from the owner: use the free TMDB key for "Where to watch" (TMDB provides watch providers, data from JustWatch, credit required) and for cast photos, since TMDB is already a connection. The IMDb rating comes from Cinemeta (it carries IMDb ratings).
27. Web browser, full screen: when a site (Pluto TV, Tubi...) goes full screen, only the page fills our window. Our "Browser" bar, the window frame and the Windows taskbar stay on screen. Fix: when the page asks for full screen, make the whole app full screen and hide our bar (WebView2 has an event for this), then restore on exit. Also the sites show a small player with big borders in normal view; consider opening them straight into full screen. Check whether Pluto TV has a Windows app, as a backup.
28. MAYBE (undecided): the "Browser" label and address bar at the top of the web browser. The owner is not sure he wants it. Ideas: make "Browser" a Home button for controller, mouse and keyboard, or hide the bar when watching. Decide later.
29. Games screens (owner likes the look, needs cleanup):
 - Games home: remove the "Game actions" button. Pressing A on a tile opens the game page directly.
 - Game page: remove the Info tab and put the info on the side of the page instead (genre, play time, last played, store, size, install folder).
 - Game page Settings: it should not only be about pictures. Put real game options in it, like other launchers (favorite, hide, rename, launch options, install folder, uninstall or install, play time, notes). Pictures are not changed there.
 - Pictures: the owner will make the game pictures like the media pictures, in one go with a different app, later. No picture settings needed for now.
 Ask where each option goes before building.
30. IDEAS (not decided), game posters: small optional badges on the poster that can be turned off in Settings: game rating, and an input tag (controller / keyboard and mouse only / both). Where the data comes from: Steam's store data lists controller support, to check. Other stores may not say.
31. IDEA (not decided): PlayStation 5 (DualSense) features: use the light bar, rumble and the mic in Mega Hub + menus. Adaptive triggers and the mic inside games only work if the game supports them, so the app cannot add them to games. Needs research (how Windows talks to the DualSense) before promising anything.
32. Browser entry: add a way to open the web browser directly (a Browser tile). Ask where it goes.
33. Top bar icons (Wi-Fi, Bluetooth, globe): they jump straight into Windows Settings pages (ms-settings:network-wifi, bluetooth, network-vpn). Make our own small in-app panels instead, in the same look: Wi-Fi (list of networks, connect), Bluetooth (devices, connect), and VPN (status, connect / disconnect). Only fall back to Windows Settings from a "More settings" row. Check what Windows lets an app do for each (Wi-Fi and Bluetooth lists are possible; connecting and passwords may need Windows). The globe is the VPN / network icon, so label it properly.
34. "Send report to GitHub" (Settings): open the prefilled issue page inside our own web browser, not the Windows default browser, so it can be used with the controller. Same for every other link the app opens (key pages, sign-ups, store pages).
35. The built-in web browser is key to everything and must be fully usable with a controller / remote: move the pointer or jump between links with the sticks and D-pad, scroll, click with A, back with B, type with the on-screen keyboard, and hide the pointer when the controller is used. This comes before the other browser items (full screen, mouse noise and stuck pointer, Home button). The owner does not want to reach for the keyboard or mouse.
36. Easynews: the owner has not signed in yet and the screen does not look good. Redo the Easynews connection and search screens with him later.
37. APPROVED PICTURE (startup chooser). After Windows sign-in, a screen asks "How do you want to use this PC?" with two cards: Couch mode (shell: Mega Hub + takes the whole screen, Windows key and other ways out blocked, only in this mode) and PC mode (normal desktop, Mega Hub + closes completely, no memory used). Move left/right, A selects, changeable any time in Settings. Quit and Uninstall always reachable in Settings, never a lock-out. The Windows key block is new (not in the app yet): needs careful testing. Screens/second-monitor work comes later. Waiting for "build".
38. IDEA (not decided, do not build): background music plays what is in the Music tab instead of a separate music folder under Appearance. The Music tab gets a "My music" folder entry so people can add their own files. Files already in the old music folder get moved there. Background music pauses when a video, game or the Music tab itself plays. Open question: when nothing is picked, play the last playlist or stay silent. Mind the 8 GB RAM goal.
39. NOTE: add a notification bell (top bar). Placement and what it shows: ask the owner before building.
40. NOTE: make a better setup screen (first-run). Do a picture first and agree it before building. Nothing built now.
41. NOTE: make our own overlay (the Home/menu over a running game) so the Windows Game Bar can be turned off or disabled. Goes with item 14 (Game Bar off switch in setup and Settings). Answered: the owner does not use Game Bar for anything and dislikes it, so our overlay only needs the Home menu. Nothing built now.
42. Games row: the big background picture should change as soon as a game is highlighted (like the PS5), not only after a click. Cause found: GameRowReveal waits 2 seconds before the background changes (kept calm while flicking through games). Fix when told to build: change it right away with the existing fade, or a very short wait (about 0.15 s). Mouse hover already changes the title; check hover also changes the picture.
43. DECIDED (connections tab, replaces the plan in 17): one "Connections" tab (8th card in Tabs) listing every service with status. Default for every service: "Open key page" in our browser (owner signs in by hand), then Paste, keys hidden as dots with Show. The code sign-in (link + short code) is used ONLY where a service cannot work without it (Trakt, which has no plain key for users). Real-Debrid, AllDebrid, TorBox, TMDB, Steam, itch.io, OpenXBL, SteamGridDB, Premiumize and PikPak use the key page + Paste. Picture sent and liked in idea form; confirm the 8th Tabs card, then wait for "build".
44. ICON (wanted, not built): the owner chose this app icon, saved at docs/icon/app-icon-wanted-128.png (blue rounded square, "M+" on top, game controller below). The picture was only 128x128, so it was redrawn as a sharp vector (no white edge, transparent corners): docs/icon/app-icon.svg, app-icon-4096.png, app-icon-1024.png and app-icon.ico (16 to 256). Waiting for the owner to approve the redraw. Per his rule, artwork is an optional choice and the old default stays; but he asked for this as THE app icon, so ask once whether it replaces the default. Also check the owner made it himself (own image, no legal trouble) and add it to the credits.
45. Settings: clicking a row must NOT jump the list back to the top (mouse, and controller too). It is worst when you have to click twice. Cause found: every click calls Build(), which clears the whole screen and makes a new ScrollViewer, so the scroll position is lost. Fix when told to build: remember the scroll position (and the selected row) before Build() and put it back after, on both mouse and controller.
46. COMING FROM THE OWNER (ChatGPT is making it): a version of the logo where the "+" looks like a button you can click, and it must also work with the controller. Wait for the owner to send it. This ties in with the logo opening Tabs (the logo click already works with the mouse only; the controller still needs a way to reach it).
47. GOAL (owner, target about Thursday, Dec 3): the four main things must work for real: play games, watch movies and TV shows, listen to music, watch YouTube. When those four are tested and complete, the owner hands the app to other people. The owner is installing Stremio and Debrify to take screenshots of how he wants certain Media screens set up; he will send them. Keep the Media screens in the same spirit (own code and own look, no copying). Until then: test the four things first, fix what breaks, nothing else new.

## Before the Reddit tester post (must be fixed first, in this order)
1. Search works everywhere (item 24).
2. Web browser works with the controller, full screen works, no stuck pointer (items 27, 35).
3. Video player fills the screen, with a clean control bar (item 25).
4. Tabs screen and Media home no longer broken or bland (items 10, 19, 20).
5. Keys and passwords hidden by default, keyboard has Paste (items 18, 21).
6. Real name removed from the repo (item 1).
7. A simple first-run setup that works without any keys, and a clear "known problems" note for testers.
Only post after these are tested by the owner. A tester should not have to see search or video playback fail on first launch.

48. HEADER (owner, ChatGPT picture): blue textured banner, M icon, green plus tile, pill buttons like Games. Click the green plus = Tabs button; remove the separate Tabs button; controller must reach it. Inside Tabs add an "Apps" entry and a "Home" entry (Home = all your custom stuff). Picture first, then build when told.
49. Header agreed (owner loved the picture): app icon replaces the M box, then "Mega Hub", then green plus. Clicking the icon/logo = Home (back to the front page). Plus = Tabs. Tabs on two even shelves of four, Home first, then Apps. Build when owner says build.
50. GAME PAGE (owner photo, LEGO Batman): (a) show the Info text automatically on this page, no Info button press; (b) background picture looks squished/stretched, fit it properly (Steam hero is about 3:1, screen is 16:9); (c) play the game YouTube trailer; (d) remove the "Back to games" button, B/Back already does it. Ask owner how the trailer starts (auto or button) before building.
    -> trailer: BOTH a Trailer button AND auto-start after about 10 seconds on the game page (owner agreed). Any key/B stops it.
    -> trailer correction: it plays as the background and is NOT interrupted by moving or pressing buttons on the game page; it stops only when the owner backs out to the games row.
51. IGDB BACKEND (owner will set up): a small Cloudflare Worker (free plan) holds the Twitch Client ID/Secret as Worker secrets (never in GitHub or the installer) and answers game lookups, batched. App saves results on the PC and reads them from disk afterwards (zero requests); fetch again only if missing or user presses Refresh. If the daily limit is hit, new lookups pause and the app shows saved data or Steam art. Personal key in Settings stays as the fallback. Needs: owner creates Twitch app + Cloudflare account; I write the Worker code and the app change.
    -> fallback chain for 51: saved data on PC first, then the Worker (short timeout, quiet failure), then the person's own IGDB key if set, then local Steam art, then a plain colour background. No error messages.
52. FIRST-RUN SETUP choice for game info (owner idea): (a) "Use the built-in free service" (default, the Worker from 51; may pause if many people use it) or (b) "Use my own free key" (make a free Twitch account, paste Client ID and Secret). Ask where in setup before building.
51b. DONE by owner (Dec 1): Twitch app + Cloudflare Worker "megahub-info" live and tested (Portal 2 returns correct data incl. trailer link). Worker code is in worker/igdb-worker.js. Owner is fine with the workers.dev address (contains the start of the owner email) being in the public app. NEXT (when owner says build): app calls the Worker for game info and art, saves results on the PC, fallback chain from 51, game page uses description + trailer. Secrets are only inside Cloudflare, never in the repo.
    -> Worker address renamed (owner, Dec 1): https://megahub-info.megahubplus.workers.dev (POST /lookup). Use this one in the app, in ONE place in the code so it is easy to change.
53. GAME INFO CHOICE TEXT (owner): setup/Settings explain the two options and say the recommended best is your own free key (free Twitch account, about 10 times better); the built-in free service is for people without a Twitch account, is limited and can pause but only game info is affected, never the whole app. On GitHub and Reddit explain we use a Cloudflare Worker so others can copy the idea (worker/igdb-worker.js). First-run setup screen version still to build, ask where.
54. SETTINGS ORGANISATION (owner): settings feel whacked and out of place; reorganise into clear groups. Owner does not know where things go, so propose a grouping as a picture first, then build. Owner will think about the setup-screen layout.
55. RETRO GAMES (owner asked): app has no emulator/ROM support yet ("Retro" only means a 4:3 tile shape). Idea: ROM folders + chosen emulator per system + launch from the app, and ROM filename cleanup for game info lookups. Own feature, ask where, free/legal emulators only with credits.
56. SETTINGS MESSAGES (owner): when something does not work (e.g. "NordVPN is not installed on this PC") the message must show where the owner is looking, not far down the page. Show it in a box in the Settings area, pinned and visible without scrolling. Ask owner exactly where. Related: 45 (click must not jump to top).
57. REMOVE NordVPN settings and everything VPN from the app for now (owner: no VPN for right now). Also remove the VPN icon in the Game Row header if it opens VPN settings only.
58. SETTINGS STATUS LEAKS (owner): a message like "NordVPN is not installed" from one section (Power) still shows after switching to another section/tab (controller view). Messages must clear when the section changes and belong only to the row that made them.
59. SETTINGS MOUSE WHEEL (owner): mouse wheel must scroll the Settings list, with a soft tick sound per step like the scroll noise in the owner favorite game. Use our own light tick sound (do not copy the game sound). Sound follows the existing sound on/off setting.
