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
