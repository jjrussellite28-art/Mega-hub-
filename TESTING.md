# Mega Hub + : test list (results go here)
Status per item: [ ] not tested, [OK] works, [FIX] needs work (with his note).
Build under test: e3db467 (green).

## Batch 1 (start here)
1. [OK] Update works, build number changes (Settings > Update & Help > Builds)
2. [OK] Restart: Couch / PC picker shows on the TV (screen choice: he will look again, undecided)
3. [OK] Couch pick: full screen on the TV, no title bar or taskbar
4. [ ] PC pick: normal window on the laptop screen
5. [FIX] Settings > Screens: help lines readable and green labels OK; BUT the other pages (Network, Power, Phone, Update & Help, and the rest) still need the same explanations; 2 rows look slightly misplaced (which ones: ask him)
6. [ ] Pad keyboard: opens on a text box, keys move with the pad, B closes
7. [ ] Pad mouse: RT click, LT options bar
8. [ ] Pad buttons: change one button in Settings, it works
9. [ ] Controls practice runs and can be left (hold B)
10. [ ] Fix game panel on a game page (Open game folder, Run as administrator on/off)

## Batch 2
11. [ ] Emulators tab opens, badges show, official site opens
12. [ ] Emulator download (one small one)
13. [ ] ROM game shows in Games and launches
14. [ ] RetroAchievements news (needs his key)
15. [ ] Files tab: Downloads, open, back, sort
16. [ ] Files: recycle (X twice) on a test file
17. [ ] Mods: install and undo on a test mod
18. [ ] White-box switch in setup / Settings
19. [ ] Remote tab: Magpie row (download, start, Stop upscaling)
20. [ ] Guide menu shows "Stop upscaling" while Magpie runs

## Batch 3
21. [ ] Achievements tab (Exophase inside the app) opens and searches
22. [ ] VR tab tiles open the right program / official page
23. [ ] VR overlay: SteamVR starts by itself, Mega Hub + appears in headset
24. [ ] VR overlay: laser click, scroll
25. [ ] VR overlay: Quest buttons (A/X, B/Y, grip, stick)
26. [ ] Memory in use (Developer options) after 10 minutes

## Notes he gave (saved only, not worked on yet)
- Settings: Developer options sits outside the list box; make it part of the hub
- Settings: go through every page one by one with plain explanations (Screens done)
- Memory 655 MB: look at trimming (web engine only when needed, picture cache limit)
- Native Steam + RetroAchievements achievement search (he does not want the Exophase embed long term)
- Top-right "Desktop Mode" button: make it switch the app between Full screen and a small Window (so others can test in a window); the old "hide to desktop" job moves to the Windows key / Alt+Tab or a second small control. (his idea, 2026-12-05)
- Show the build number (0.1.<run number>, newest 0.1.493 at 2b2ec69) in Settings: Developer options and an About line. Keep numbering 0.1.N as is, never reset. (his request)
- Update: do not show the white Windows installer window on the desktop. Show the update progress inside the Mega Hub + screen instead (run the installer silently, app shows download/install progress, then restarts). (his note, 2026-12-05)
- Poster/cover border (seen in his close-up photo): the picture has square corners but the glowing border is rounded, so they do not match. Clip the picture to the same rounded shape (inner radius = border radius minus thickness) so the border hugs it evenly. Check all tile shapes. (his note, 2026-12-05)
- Background art: he thought an Xbox-site picture was a zoomed crop; that art is fine, no change needed.

## Rule (his request)
Everything he gave feedback on and I fixed goes back on the list as a RETEST. New things are NEW tests. Results get saved here as [OK] / [FIX] + his words.
Retests in batch 1: 2, 3, 4, 5 (picker, fill screen, laptop window, Screens page help), 6 (keyboard cut off fix).
- BUG (seen many times, app version): "Controller connected" notice splits across two screens. It must stay whole on one screen, the right-hand side of the screen Mega Hub + is on. (his note, 2026-12-05)
- Picker at start: screen choice NOT confirmed as missing. He will look again before anything is decided. Do not build.
- Settings help text: on rows with a short help line (Second screen helper, Screen lock, ...) the text sits in the middle instead of at the left edge like the other rows. Cause: text box with a max width gets centred. Fix: align the help line to the left. (his photo, 2026-12-05) FIX IN NEXT PASS
- BUG (photos, 2026-12-05): in Settings, while a choice list is open (e.g. "Couch mode shows on") and the pad moves up/down, the page behind jiggles up and down for a split second. Likely the whole page is rebuilt on every move and the scroll position resets. Fix: only repaint the popup, keep the page and its scroll still.
- BUG: the mouse arrow shows up sometimes while moving through Settings with the pad. It should stay hidden when using the pad.
- BUG: "Identify screens" shows its text twice (new help line + the old value on the right). Hide the old value when it repeats the help line; check other rows.
- Choice popup (Couch mode shows on) otherwise works: Automatic, 1 (1920x1080, main), 2 (3840x2160, ticked) listed. He uses it to pick the TV.
- FOUND: "Pad buttons" and "Controls practice" were never listed in any Settings page, so he could not find them (tests A8, A9). Fixed in the next build: Settings > Controller > "CONTROLLER MOUSE" section. Also help text left-aligned.
- PROOF (photo 1, 2026-12-05): the mouse arrow shows in Settings > Controller next to the title while he uses the pad. Happens all over the app, not just here. Fix: hide the arrow while the pad is used; show it only when the real mouse moves.
- BUG (photo 2): in the "Button icons" choice list the page behind shows through the popup, so labels like "Guide button bar: minimize full-screen games" overlap the choices. Make the popup background solid. Same popup is used for all choice lists.
- Settings > Controller already has a "Test your buttons" row ("See every button light up") next to my new "Controls practice": two similar rows. Decide: merge or explain the difference in the help lines.
- FIX NEXT UPDATE (he has asked several times): the Mega Hub logo at the top left must take you to the Home screen (A or click). Check it on every screen.
- IDEA: Games home: when the top bar is hidden, move the games (cover, title, buttons) up a little; when the bar comes back, shift down smoothly. (his photos, 2026-12-05)
- Browser (private browser): he could not find a search bar. Make search / address entry obvious and controller-friendly. (his note)
- Browser sign-in: Windows' own passkey/PIN window ("Windows Security") appeared split / on the other screen. That window belongs to Windows, so Mega Hub + cannot move it. Possible help: Settings > Screens > "Main screen (Couch mode)" = the TV so Windows puts its windows on the TV. Test this.
- A6 (pad keyboard): no answer yet, only notes.

- Built (not pushed yet): app tiles from shortcuts (e.g. Debrify) now use the real program icon, no white arrow badge. Retest: Home > Your apps. He may supply a custom icon later (optional).

NOTES (keyboard, from Web links screen):
- On-screen keyboard (all keyboards): pressing Up from the top key row jumps to the top banner instead of staying in the text box/keys. Fix focus so Up stays inside the keyboard; banner only reachable by deliberate move.
- Add a "Copy" button (PS3 style): move a cursor/selection over the typed text (starting from the end, or move the bar anywhere with the pad), then Copy. Also move the text cursor left/right with the pad.
- Restyle keyboard to feel Steam/PlayStation/Xbox: he can send reference pictures.
- Web links hint text: "Start on the controller" should say "Options" (the button name).

RESULT A4: needs work. Picked PC on the picker: Mega Hub opened but not on the laptop screen / not as a window as expected (he is unsure which). Likely cause: "App fills the screen" (default On) forces full screen, and the placement may ignore the PC choice. Check: PC choice should land on the laptop screen; decide with him whether PC = window or filled laptop screen.

CHANGE (replaces the picker-at-every-start idea, from A4 feedback):
- Picker (Couch / PC) appears only when Windows starts / Shell mode / auto-start at login.
- Choosing PC = Mega Hub quits completely, you are on the normal Windows desktop.
- Choosing Couch = full-screen Mega Hub on the TV.
- Opening the app by hand (app version): NO picker, it just opens full screen (App fills the screen).
- Clarified: the startup picker belongs to Shell mode ONLY. App mode never shows it and has no "start with Windows" picker option (remove "Couch / PC picker at start" row and PickerAtStart for app mode).

RESULT A6: needs work (more fixing + retest). Photo: in PC/app mode the pad keyboard ("Mega Hub + · keyboard", full Windows-style keys) is cut off at the screen edges, and Windows' own search/taskbar stayed on top and took the click.
NOTES from A6:
- Add a "Windows" tile on the Home screen: go back to the normal Windows desktop/PC (also in Shell mode) while Mega Hub stays handy, e.g. to edit files.
- Window border/taskbar still shows in app mode: the app is not truly covering the screen; the taskbar sits on top and clicks reach Windows (e.g. hit "Run as administrator"/"Remove from list" of Windows search). Make the app cover the taskbar and stay on top while focused.
- Pad keyboard must appear first/in front, fully visible (fit to the screen, not cut off).
- Clicking the Mega Hub search bar opened the Windows on-screen keyboard/search: must not happen. Use our own keyboard only (or hook Windows' keyboard as fallback). He likes our keyboard but could not see it to test it.
- Clarified: the border/taskbar problem is NOT a separate bug. It goes away with the Desktop Mode button rework (Full screen vs Window). Don't fix separately.

RESULT A7: partial / works better. Controller mouse feels a lot better, no longer drifting up constantly. Problems: pointer reaches the Windows taskbar/edges and white window borders show at the top of the screen, so A clicks hit Windows (taskbar, search) not the app. Fix: keep the pad mouse inside the app screen (cover taskbar / clamp), tied to the Desktop Mode rework. He wants mouse and keyboard functions better overall.

NOTE (A7 related): after clicking into another Windows window with the mouse, the pad stops controlling Mega Hub + until he clicks Mega Hub + again with the mouse. Idea: when Mega Hub + is not the active window, a pad press (e.g. Guide/Xbox button) brings it back to the front and gives it focus. Needs care so the pad never controls other apps by accident. Decide with him.

RESULT A8: works (he changed Escape from B to X and it worked), but needs fixing. Notes:
- Rename "Pad buttons" to something like "Controller mouse & keyboard buttons" (his suggestion: "controller mouse keyboard switching"). "Pad buttons" sounds dumb.
- Defaults stay as they are; player can change any of them. Add a "Reset to default" button at the very top of that page.
- Bottom button hints (A Open / Y Favorite / X Sort, "Change" etc.) differ between windows and sometimes show wrong things (e.g. "left/right Change" and "A Change" on rows where left/right should not change anything). Make the hint bar consistent everywhere, and only show what really works on that row.
- Mega Hub + bottom button hint bar and top bar stay on screen for 1-2 minutes instead of hiding (photos). Check the auto-hide timers.
- Settings left list: "Developer options" still sits outside the box (not fixed yet).
- Mouse over the Settings left list while scrolling with the left stick (mouse/keyboard mode) plays the menu click sound repeatedly. Mute or throttle the sound for scroll/hover.

NOTES (A8/A9 area, hint bars):
- Keyboard mode / pad mouse: put the options/hints at the BOTTOM like in Couch mode (he will send Couch-mode pictures as reference).
- Hint bar: don't show direction/stick hints ("Change" with left/right arrows) at all. No joystick left/right to change a button's job on the "Pad buttons" page (A to change only). Hints show only real actions.
- YouTube site mini bar (browser): same, remove the direction hints. The mini bar should auto-hide (he said "5 minutes", ask/confirm; likely much shorter) unless the mouse hovers over it or the pad focuses it (reachable by moving the pad down onto it, since it's clickable).
- A9 (Controls practice) not answered yet.
- Why: on the "Pad buttons" page he scrolled with the stick, nudged left by accident and changed a button. Stick left/right must never change a job. Only A opens a change. (Also protects against accidental changes on other pages.)
- OPEN QUESTION (re-ask later): how long until the browser mini bar auto-hides (5 seconds? 5 minutes?). He doesn't know yet.

RESULT A9: works, he likes it (buttons turn green, hold B to leave). Needs a redesign: grid is cramped and bottom rows are cut off/overlapped by the hint bar. Steam-style instead: ONE button per step, big picture of a controller with that button highlighted in a colour, "Press A", then next. Keep: green when it works, hold B to leave. Merge with "Test your buttons" (see earlier note). Needs a picture mockup before building.
- Controls practice: while inside it, ONLY holding B (leave) acts. Guide button, menus, bars, LB/RB tabs etc. must not fire; they only light up their step.

BUG (game page, all games; worst on Lego Batman 1 and 2, slightly better on 3): a dark panel/bar (the "Steam / PC game" info strip) covers the bottom of the action buttons row (Play, Favorite, Pictures, Info, Mods, Fix game, Trailer are cut in half) and hides the rest. Fix layout: buttons fully visible, nothing overlapping, content scrolls or fits. Blocks A10 (can't reach Fix game > Open game folder properly). A10 untested.

RESULT A10: BLOCKED (can't test). Pressing "Fix game" shows its options at the bottom, hidden behind the black bar/border. Redesign: Fix game should open a centred popup list like the Settings choice popup (title + rows: Verify files, Run as administrator, Open game folder, Reinstall), with B to close. Solid background. Retest after build.

NOTE (Settings > Look & Screens > Home layout): remove the other layouts (Dashboard, Library, Poster) for now. Keep only the Game Row look as the one default; rename it "Default", drop "(one row, big title)". He does NOT want one long single row of games: change to a nicer arrangement (not one long row). Needs a picture before building. Ask how (rows/grid?) when we get there.
- Home layout (confirmed): REMOVE Dashboard, Library and Poster entirely (glitchy, out of date; redo one at a time later, each needs updating as the app grows). Keep one, name "Default". The games wrap: when a row reaches the edge of the screen the next games continue on the row below (PS5-style but more games visible). Not one long scrolling row.

RESULT B11: Emulators tab opens. Notes: pressing "Get" opens the official website link in a browser. He wants it to download inside the app instead. Feasible only for emulators with a stable official download (e.g. GitHub releases); the rest keep opening the official page. Download only on his A press, from the official source, with progress shown in the app, then offer to start the installer. Check each emulator's official link first. (Open: confirm which emulators.)
- B12 question: he has RetroArch on Steam. Check that the Emulators tab detects the Steam copy (look in steamapps/common/RetroArch, all Steam library folders) and shows it as installed; only offer the website/download when none is found. Unverified: today it looks for "retroarch.exe" by name; folders searched not confirmed. Verify in code before the fix pass.
- Emulators idea (his): pressing an emulator tile gives two choices: (1) "Download from the official site" (opens the official page, or in-app download where a stable official link exists) or (2) "Put it in this folder": a Mega Hub emulators folder (opens it), and once the emulator is in there, the app detects it automatically. Ask where the folder should live (e.g. Documents\Mega Hub +\Emulators) and whether to keep scanning Steam/Program Files too.
- Steam copy of an emulator (RetroArch): do NOT move it (Steam would break/re-download it). Detect it in place (Steam libraries) and use it from there; optionally "link" it so the Emulators tab shows it as installed.
- DECISION (his, overrides the Steam-detect note): Emulators tab only accepts the official-website version of an emulator, NOT the Steam version. The "Put it in this folder" text says it must be the official-site version, not Steam. Don't scan Steam folders for emulators.

B11 result: opens, OK (change requests noted above). B12: UNTESTED for now (he isn't ready to download an emulator). Revisit after the emulator folder/in-app download is built.
B13: UNTESTED (no ROMs on his PC yet).
- CONFIRMED again (photo of Tabs screen): the hand/mouse pointer still shows while using the pad (here over Games). Hide it until the real mouse moves; high priority.
- Tabs screen: bottom row (Emulators, Files, VR, Achievements) is cut off by the taskbar/edge: part of the full-screen rework.

RESULT B21 (Achievements tab, tested early): Exophase opens inside the app. Bug: the Guide button bar (Resume, Home, Switch, Volume, Wi-Fi, Mouse, Settings) sits far to the right / partly off screen over the website. It must always be centred on the screen the app is on. Likely part of the multi-screen/full-screen placement work. Also noted: the search/typing on the Exophase page not yet tested; he still dislikes the embed idea (native Steam + RetroAchievements search pending).

NOTES (notifications, top bar bell):
- Bell button: the pill should always be black; the BELL icon turns blue when there are unread notifications (photo shows a blue pill with a white bell and "2"). Count style stays.
- Notifications screen: the pad must be able to focus each notification (hover) and delete just that one (A opens it / a button deletes it), besides "Y Clear all".
- Notifications screen hint bar shows "Scroll" with up/down arrows: fine here (real action), but keep hint consistency rules.

RESULT B14: needs work, not usable. API key entry layout is bad (Settings > Accounts & Add-ons > RetroAchievements key and the other key rows):
- Remove the long explanatory text at the bottom of the screen.
- Row should have a "Get your key" action that opens the official key page in the in-app browser / default browser so the user can copy it from there.
- Paste step: opens as its own popup window (like the Settings choice popup), with the on-screen keyboard + Paste button, not the cramped text box on the page.
- Apply to ALL key/ID rows (Steam, Xbox, itch.io, SteamGridDB, IGDB, Discord, RetroAchievements). Each user enters their own keys.
- B14 detail (photo): choosing a key row jumps the page to the very bottom into a text box under a wall of help text (Xbox, itch.io, Discord, Steam, SteamGridDB, IGDB, Add-ons). Scrolls the page away from where he was. The popup redesign fixes this; also move each help text under its own row as a short one-liner (not a big block at the bottom). Left Settings list in the photo is clipped on the left edge (screen placement issue).

RESULT B15: works, he likes it (neat, Files opens, Downloads show, recycle button there). Ideas: add a Recycle Bin view (see/restore deleted items); show other download locations too (he will send a picture from another app as reference). Recycle (B16) not tested yet.

B16 (partly seen in photo): the message "Screenshot 2026-11-11 065026.png moved to the Recycle Bin. You can restore it from there." appeared, so recycling worked (he used a real screenshot; restorable). Confirm result with him.
NOTE: status messages like this one sit as permanent text at the bottom of the screen. Make them a small toast bubble (bottom/right of the screen) that fades after ~3-5 seconds. Apply to all status lines (Files, Settings, etc.). Exact seconds: ask later.
B16: app said "moved to the Recycle Bin", but he did not see the file in the Recycle Bin afterwards. Unconfirmed: check where he looked (Windows Recycle Bin vs X "Recycle bin" button in the app). Verify the code uses the real Windows recycle (SHFileOperation FOF_ALLOWUNDO / FileSystem.DeleteFile with RecycleOption.SendToRecycleBin), not a plain delete.
B16: works (moves to Windows Recycle Bin; code verified). To build: a Recycle Bin view inside the app (list, restore, empty). Already noted.

B17: UNTESTED (no game/storage for a mod yet). Mods screen opens and looks good. IDEA (his): mod downloads go through a small mod download manager inside the app, controller-friendly, separate from the Files/Downloads tab: download the mod, back out, then in the manager pick the mod and choose the game; the app copies it into that game's correct mod folder (user shouldn't need to know folders). Keep an undo. Needs a picture before building. Only official/legal mod sources.

B18: NEEDS WORK (he already tried it): the switch that stops Windows drawing a white box around buttons (setup step "White box in Windows?" / Settings > Controller). It did not remove the white borders. Likely the setting does not work on his Windows version (code says so). Needs a real fix or a different method; ask what he saw. Ties to the "white borders at the top / taskbar" problem.

RESULT B19 (Remote tab) NEEDS WORK:
- He installed Xbox streaming (Greenlight) but the Remote tab still says "Not installed" and he cannot do anything from the couch. Cause (code): RemotePlay.GlPath() only checks %LOCALAPPDATA%\Programs\greenlight and Program Files\greenlight for Greenlight.exe. Fix: also check Program Files (x86), the Start Menu shortcut and the Windows uninstall registry entry; show "Installed" when found; if not found offer "Pick the file" with the pad. Must all work from the couch (no PC visit).
- Magpie row will likely have the same problem (same detection style): verify after fix.
- Remote screen layout is crammed: two columns of long rows with tiny text, last rows cut off at the bottom. Redesign: bigger text, clearer grouping (Xbox, PlayStation, Sunshine/Moonlight, Upscaling), nothing cut off. Needs a picture.

IDEA (his): everything the app downloads (emulators, Greenlight, Magpie, mods, installers) goes into ONE Mega Hub + folder, and the app tells the user plainly where it is (e.g. "Saved to Documents\Mega Hub +\Downloads", with an "Open folder" button reachable by pad). Setting to change the folder. Ties to the emulator folder, mod download manager and Recycle Bin ideas. Ask where the default folder lives.
B20: skipped (Magpie not installed).

RESULT B21 (Achievements tab): Exophase works, he likes it. BUG: does not stay logged in. Cause (code): the tab uses the default "webview" profile, which acts as the private browser and wipes cookies on close (BrowserView/WebViewHost: priv = folder=="webview" && Scope==null). Fix: give Achievements its own saved profile folder (e.g. "achievements") so the login stays; keep Private browser private. Possibly the same for other embedded sites that need a login (Store, YouTube account). Nothing else to test on Achievements.

VR tab (photo): text is cramped/wordy, tile texts too small and "Installed" label overlaps the first tile; wording needs cleanup (shorter, plain). VR tests C1-C6 UNTESTED (no headset yet; he will get one).
IDEA (his, future): fewer separate VR apps needed; or a VR-only project tied into Mega Hub +. Honest limits: PC VR needs a runtime (SteamVR/Oculus/OpenXR) and a streaming link (ALVR/Virtual Desktop/Quest Link); a Quest-native app is a separate large project (Android/OpenXR, needs his headset + dev mode to test). Options to discuss later; park until he has the headset.

RESULT C7 (memory): Developer options shows "Mega Hub +: 1042 MB, video player: 0 MB" (was ~655 MB earlier): too high and growing. Needs trimming (free web engine when not on a browser tab, cap picture cache, find leaks). Measure before/after.
NOTE (top-right Wi-Fi and Bluetooth buttons, photo): both open the Windows Settings window; he calls it horrible and wants it fixed. Build in-app controller-friendly panels:
- Wi-Fi: list networks, connect (password with our keyboard), disconnect, signal bars. Feasible with Windows netsh/Native Wifi API.
- Bluetooth: list paired devices, connect/disconnect, pair a new one. Feasible via Windows' Bluetooth APIs (WinRT DeviceInformation pairing); needs testing on his PC; if pairing can't be done in-app, fall back to opening Windows' Bluetooth page only for pairing.
Needs a picture before building.
- Memory: he has also seen it reach ~1200 MB. Fix is needed (target well under 500 MB idle). Measure per tab to find what grows.

NOTE (contributors, later): add a short "How to help" / CONTRIBUTING page: testers and contributors welcome; contact privately for contributing questions; Mega Hub + is a free project: no money, no payment for contributors, and no donations accepted. Contact method: undecided (GitHub Discussions/private message, or a project-only email he creates). Do NOT put his personal email or real name in repo files. Contributors keep credit via the credits screen; GPL-3 applies to contributions.

PUBLIC BETA PLAN (his goal): post publicly as a big beta ("nothing is confirmed, much is not working") to see if people want it (aim: ~5 testers), find helpers, and decide public vs private. Contact: GitHub Discussions + Reddit (no email). No money, no donations. Mission line: "a PC with all the power of a PC, in a console-style interface: never need to get up or touch a keyboard and mouse". Later: ask other projects (Stremio, Debrify, emulator teams) for support on controller support; no promises, approach after there's traction.
MUST-FIX BEFORE TESTERS (priority): 1) full-screen/Desktop Mode rework (taskbar and borders, pad mouse stays in the app, bars centred, nothing cut off); 2) picker Shell-only + PC choice quits to Windows + Windows tile; 3) game page buttons covered by the bar + Fix game popup; 4) pad mouse hidden, one consistent hint bar, bars auto-hide; 5) Developer options inside box, Home logo goes Home, silent update with progress; 6) in-app "Beta" notice + feedback button to Discussions. Later: key-entry popup, Wi-Fi/Bluetooth, memory trim, Recycle Bin, emulator folder, Controls practice redesign.
Tell testers: installer is unsigned, Windows may show "Windows protected your PC" (More info > Run anyway).

NOTE (GitHub README, later, "not now"): make the Mega Hub + repo page look like the Debrify one he showed: centred logo, name, one-line tagline, badges (latest release, stars, downloads, GPL-3.0 licence), a link row (Download · Features · Platforms · Reddit · Discussions), then sections ("What is Mega Hub +?", features, screenshots, how to install, "Beta: nothing is final", how to help, credits). No real name, no personal email; contact via Discussions/Reddit; no donations.

BUILT (batch fix pass 1, retest): 
R1 Startup picker only in Shell mode; app opens straight full screen (picker row removed).
R2 Pointer hides while using the pad (including over tiles); returns when the mouse really moves.
R3 Top-left Mega Hub logo always goes Home.
R4 Settings left list stays inside its box (Developer options).
R5 Game page: buttons scroll into view, not cut by the bottom; "Fix game" opens a centred solid popup (B closes).
R6 Update is silent (no white installer window).
R7 Settings > Update & Help: "Send feedback" (opens GitHub Discussions; turn Discussions on in the repo) and "About this beta".
DECISION (his): the Desktop Mode / Windows tile goes on the HOME screen (replaces the top-right "Desktop Mode" button idea). Pressing it minimizes Mega Hub + to the normal Windows desktop; works in Shell mode too. Exact spot on Home: show a picture first.
DECISION (README link row): only links that exist now: Download (latest release), Features, Discussions. No Website, Discord or Reddit until they exist.
PHOTO (he is in full-screen mode, new build): R4 OK: Developer options is now inside the Settings list box. NOTIFICATION BUG still there: the "Controller connected / Battery: unavailable" popup is split across the two screens (small copy on the laptop, a ghost box over the TV banner). Keep it whole, on the screen the app is on, bottom/right.

PRIVACY AUDIT (before public testers), 2026-12-05:
- Repo files: no email, no API keys/tokens, no IPs, no Wi-Fi names, no city/street. No real full name found (only the handles jjrussellite28-art, russellite06 and "Russellite Studio"). Installer ships only exe, licences, OpenVR dll, mpv; none of his settings.
- His keys, Wi-Fi and settings live only on his PC (%APPDATA%\MegaHubPlus), never in repo/installer. Developer options is OFF by default; it shows on his PC only because he turned it on (10 taps on Build number). Testers start with it off.
- FOUND: 3 early commits (ba65942, 73bebe2, e9c97bd) carry his personal email as author. Needs his decision (rewrite history + force push, or leave).
- FIXED (local, not pushed): log reports now hide Windows user name, profile folder and PC name.
- TODO: NOTES.md line about "real name still in files" is stale; update. Add a one-line "Turn off Developer options" row.

## Safety and removal note (user asked 05:40) - NOTES ONLY, not built
Goal: plain-English, step-by-step removal; no jargon; goes in the README, the GitHub beta post and the Reddit post.

What Mega Hub + changes on a PC (only if the user turns it on):
1. Shell mode: Windows shows Mega Hub + instead of the normal desktop. Undo: Settings > (Start screen) choose PC mode, or uninstall (uninstaller restores it).
2. "Stop Windows' white button box": one Windows controller setting. Undo: switch it off in the same row, or uninstall.
3. "Run as administrator" on a game's Fix game popup: Windows remembers it for that game. Undo: press it again. (TODO: uninstaller should clear these.)
4. Steam auto-login switch by the profile switcher.
Left on purpose after uninstall: screenshots (Pictures > Mega Hub +), emulators downloaded through the app (Programs > Emulators). TODO: uninstaller asks whether to remove them too.

Plain removal steps (draft for README/posts):
1. Open Mega Hub + > Settings and switch Shell mode off (choose PC mode). If you can't open the app, sign out and in; Windows opens normally unless Shell mode was on.
2. Windows Settings > Apps > Installed apps > Mega Hub + > Uninstall. This removes the app and everything it saved.
3. Optional: delete the Pictures > Mega Hub + folder and Programs > Emulators if you don't want them.

Wording rule: do NOT promise "it can never break your PC". Say: beta, free, as-is, GPL-3.0 includes no warranty; only changes what you switch on; here is how to undo each. Claude is not a lawyer; user may want to read the GPL warranty section (GPL-3.0 sections 15-16).

## Note 05:45 - mode button (NOTES ONLY, not built)
The black "Desktop mode" bar should be pressable and switch the app between modes. Names must say it is the APP, not the shell: "App desktop mode" (full screen) and "App window mode" (a normal window). Shell mode stays separate (Windows start-up). Open: what is the third one? Picture first before building.
