# MegaHub: notes for any AI helping with this project

Paste this file first, then ask for ONE small change at a time.

## What MegaHub is
A Windows-only controller-first home screen and shell, written in C# on .NET 8 with WPF (WebView2 for the built-in browser).
Two modes: **Light** (a normal window) and **Shell** (full screen, always on top, locks the Windows key and Alt+Tab).
Owner: "russellite06". The owner is a project manager, not a programmer, and builds with AI help. Explain things in plain language.
The project is meant to be sold one day, so every line must be original.

## Rules that must never be broken
1. **Original code only.** MegaHub is *inspired by* CouchHUD (by GitHub user kewe87, GPL-3.0). Do not copy, port or paraphrase any CouchHUD code. Say "inspired by", never "based on".
2. **Never run as administrator automatically.** Admin mode is optional and always asks first.
3. **No donation pages or payment links for kewe87.** The Credits screen only links to his existing pages.
4. **Keep Kid mode** (browser allow-list with a parent PIN) working.
5. **Never delete user data without a confirmation.** The kill switch must never delete anything.
6. Do not argue with the owner. Keep answers short and plain.
7. Change **one thing at a time**, and touch as few files as possible.

## How the owner works
They send screenshots and notes from a phone. Nothing is built until they say "begin building"; then everything is built in one combined pass.
After a change: close MegaHub, run `Check-Build.cmd` in the repo root. It writes `build-log.txt` beside it. Send the errors back.
The log while running: `%AppData%\MegaHub\log.txt`. A copy of the last working version is in `backup-v16\`.

## Folder layout (src\MegaHub.App unless noted)
- `MegaHub.Contracts` (separate project): `TileInfo` (Title, Subtitle, Glyph, ImagePath, OnSelect), `IModule`.
- `MainWindow.xaml`: the whole window: top bar, tabs, tile list (`Tiles`), notification panel, welcome screen, code panel. Tile styles: `TileItemStyle/TileTemplate` (normal), `BigTileItemStyle/BigTileTemplate` (setup), `WideTileItemStyle/WideTileTemplate` (text-heavy pages).
- `MainWindow.xaml.cs`: screens stack (`ScreenDef`, `Navigate`, `GoBack`, `ShowScreen`), tabs (0 Home, 1 Browser, 2 Settings, 3 Power & System), input (`OnPadButton` for controller, `Window_PreviewKeyDown` for keyboard), setup steps (`ShowSetup`, `BuildSetup`, 9 steps plus the "All set" tour), Settings pages (`BuildSettings`, `BuildSettingsRoot`), notification panel.
- `MainWindow.Extras.cs`: Guide-button menu, Shell lockdown, controller-as-mouse for Windows pages and chosen apps (`ControlWindowsPage`, `IsMouseApp`), browser tab pages, voice commands, Windows Security watch and quick scan.
- `MainWindow.Codes.cs`: `#` shortcut words ("codes"), secrets and hints, emergency keys page, factory reset, uninstall, side panel of codes.
- `MainWindow.Screens.cs`: multi-screen support and the NordVPN page.
- `MainWindow.V17.cs`: top-bar status icons (network, Bluetooth, VPN), Developer options page, quick tour tiles, NordVPN window helper.
- `Services\`: `AppSettings` (settings.json; Demo mode resets it every launch), `ControllerService`, `ControllerMouse`, `ExternalWindowControl`, `ModeManager` (Light/Shell), `KillSwitch`, `FreezeWatchdog`, `BlockList` (browser block lists), `VoiceService`, `VpnService`, `ScreenService`, `ThemeService`, `SoundService`, `MusicService`, `PowerStatus`, `Log`.
- `BrowserView.cs`: the built-in WebView2 browser. `InfoDialog.cs`, `PopupMenu.cs`, `OnScreenKeyboard.cs`, `CreditsView.cs`: on-screen overlays that work with controller, keyboard and mouse.

## Conventions
- A screen is a `ScreenDef(title, buildFunction, refreshAfterSelect)`. The build function returns a list of `TileInfo`. Add a tile = add a `TileInfo` to the list.
- Pages with long text must be listed in `WideScreens` (MainWindow.xaml.cs) so they use wide tiles.
- Icons are Segoe Fluent Icons characters written as `"\uE###"` in new code. Older code has the characters pasted directly (they look invisible). Edit those lines carefully.
- Every overlay must handle controller (A/B/D-pad), keyboard and mouse.
- Wording: plain, friendly, no jargon (say "shortcut word" not "code", "Quick scan" not "Defender scan").
- Use Log.Info / Log.Error for anything that could go wrong.

## Known limits
- No one has been able to run the code from the cloud; the owner's PC is the only real test.
- The Windows UAC permission screen can't be controlled by any app.
- NordVPN CLI flags (-c connect, -d disconnect) are unverified on all versions.
