# MegaHub: ideas and fixes not built yet

(Last updated Oct 30. v18 added clickable Wi-Fi/Bluetooth/VPN top-bar icons and "Add a game or app" in My Apps (file browser, rename, remove); untested. Built and waiting to be tested: the v17 pass: Developer options, setup steps 8 and 9, quick tour, wide tiles, Secrets page, status icons, NordVPN window fix, renames.)

## Waiting on a decision from the owner
- Controller-only way into the Windows Settings search box (suggested button: Y). Windows' own search box traps the D-pad focus.
- Remove the on-screen Back button, or make it selectable with the controller? (Owner undecided.)
- Real feedback link. The Send feedback tile currently opens reddit.com as a placeholder (`FeedbackUrl` in MainWindow.Codes.cs).
- A hosted URL for the optional "update shortcut words" list. JSON format: `[{ "code": "word", "action": "open:Steam Games" }]`. Action kinds allowed: `open:`, `theme:`, `say:`.

## Ideas parked
- Custom sounds: let people add their own sound files (owner wants this eventually, not yet).
- Mirror mode for a second screen, and helper tiles on the second screen.
- Block background apps (Calculator and so on) from opening in Shell mode unless launched from MegaHub; a "command key" to allow them (undecided).
- UAC helper service, AI/Copilot tile, "Find anything" search, native Accessibility and Time & language screens, Everything Bar rework.
- Group some setup steps together (the owner will say which).

## Things to check after testing
- Does the NordVPN page connect and disconnect (`-c` / `-d`)?
- YouTube Kids shows a blank page. Not diagnosed yet (look in log.txt for "Browser:" lines).
- Does the second-screen question still appear when the person only has one screen?
- Does the Wi-Fi / Bluetooth / VPN icon row look right on the top bar?

## Owner's wish list from Oct 30 (HOLD: do not build until told)
- URGENT, open: owner says the file downloaded from the GitHub release is "just a file", not the zip. Need name/size from Properties. Possible causes: clicked a Source code link, browser dropped .zip, or bad upload (re-upload MegaHub-Beta.zip).
- Music: the built-in tracks (Night, Sparkle, Drift, Post, Horizon...) all sound the same. Owner wants real variety and more tracks.
- Music loudness: at 100% on the MegaHub music slider it should be as loud as the PC's own volume; owner doesn't want to turn the TV up. Same for sound effects. (Idea: louder/normalized output so 100% is truly the maximum.)
- Let people add their own music and sounds (custom sounds, already parked).
- Let people pick their own free animated backgrounds (we don't ship them, so no copyright worry). Keep the current backgrounds, but make them better: more design, more art, shinier, "really cool gaming" look.
- Tiles: owner likes them a little but not always; wants a rework/look at the design.
