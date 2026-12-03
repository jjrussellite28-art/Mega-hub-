1g. UPDATE 02:46: Moonlight-in-Mega-Mobile test build is GREEN on branch 'moonlight' (workflow Moonlight test build, artifact MegaMobile-moonlight-test). Not on main/Beta yet. Next: install the test APK on the phone, press Remote > Play on PC, check pairing/stream; then merge to main (keep build.yml in sync with tools/add_moonlight.py), add weekly Moonlight update check, credits for Moonlight/Sunshine in both apps. Sunshine update prompt + 'How to add this' guide are built and installed-pending (green, not yet pressed by user).
- (08:45) NEW Remote tab in Tabs screen: Sunshine, pair, Xbox (Greenlight MIT, home streaming only, no cloud), PlayStation (Sony app), Cast, how-to. Rows removed from Settings > Phone (only phone pairing + how-to stay). Debrid on/off (Y), Trakt/Easynews/TMDB guides, auto-key for RD/TorBox. ALL UNTESTED. Later: own PS client (chiaki-ng) if wanted.
- (08:30) Media: side rail built; Browser is now a main Tabs entry (private: wipes logins/history); TMDB key guide; ✔/○ marks on Connections. STILL TO DO: Debrify-style service cards with switches, show page, add-on picker with symbols, Real-Debrid auto-connect, Trakt/Easynews guides. All UNTESTED.
- (08:20) Media home now has a Debrify-style SIDE TAB RAIL (Search, Home, Discover, Live TV, YouTube, Add-ons, Settings). Next: Debrify-style Settings/service cards, show page, add-on picker. UNTESTED.
1g. Remote play, phone first (user wants it inside Mega Mobile, no separate Moonlight app). PC side DONE and installed: Settings > Phone > Remote play (install/update Sunshine, open PIN page), not yet tested by user.
    Phone side PLAN: in Mega Mobile CI, clone moonlight-stream/moonlight-android (GPL-3, ndkBuild, submodules), copy its java/jni/res into the Flutter android/app module, merge manifest, add its dependencies (bouncycastle, jcodec, okhttp, jmdns), then a MethodChannel 'Play on PC' button starts Moonlight's own pairing/stream activities inside our APK. Do it on a branch first so the green APK is never broken. Add credits for Moonlight + Sunshine. iPhone later (App Store vs GPL needs checking).
    After that: console remote (Xbox/PlayStation), then PC to TV.
# Next up (ordered). When one is done or talked about, it is moved out and the list moves up. Start from item 1 every time.
0. (user 2026-12-02) Home like Couch Hub (note 116): Favorites first, top tabs with LB/RB, game logos, blue notification bell with sound. Then the list below.

1. (IN PROGRESS 2026-12-03: Settings › Look & Screens › "Main screen (Couch mode)" built: Couch mode makes the chosen screen the Windows main screen, PC mode restores; pad mouse now works over Windows prompts; needs test on PC) screen picker + a proper shell mode so the user can run Mega Hub + on the main TV for daily testing (notes 98, 103b): pick which screen it uses, name/identify screens, everything stays on that screen, safe way out, correct sign-in/start-up. Picture first.
1a. (user 2026-12-03) Developer mode like Android: DevMode default OFF; pressing Build number 10 times unlocks it (from press 6 it says how many presses are left, e.g. "4 more presses"; then "You are now a developer"). Developer options only: a Builds row that opens a loading-screen style page for the newest GitHub build (running / green / red, progress and how long it takes) from the public GitHub Actions list, so GitHub is never needed.
1c. (user 2026-12-03 photo) Game detail screen, Pictures panel (Lego Batman): panel looks cramped and its last line is cut off at the bottom; user says it is a problem to fix right after today's list (pad keyboard test, customisable keyboard look, developer mode + Builds page). Ask the user what exactly bothers him if it is not clear.
1d. (user 2026-12-03) Pad mouse button remapping: in Settings, let each pad button be changed (click, right-click, Enter, Esc, keyboard, close window, slow/fast ...), and let the D-pad directions (or other buttons) open a chosen app, tab or shortcut. Never two buttons with the same job. Show a real picture first, ask where it goes in Settings.
1e. (user 2026-12-03, picture approved) Notifications page like CouchHUD: bright blue bell with the number, full page (newest first, unread items glowing blue), same top banner as every screen, Y = Clear all, B = Back out (same as other screens), Mega Hub + colours/background not CouchHUD's. Bell-with-sound item from note 116 belongs here.
1f. (user 2026-12-03) First-run controls tutorial for new users, like Steam Big Picture: after setup finishes, a guided practice screen with button hints in a border (pad: move, select, back, Guide button, notifications/View; pad mouse + keyboard; mouse/keyboard users get their own hints), the user tries each control and it ticks off. Can be replayed from Settings. Picture first.
1b. BUGS:  after the test round: game does not start (note 97), three-monitor shell mode (note 98, 103b: pick one screen, everything stays on it, shell mode locked with emergency exit only), tabs must work the same everywhere (note 93), Guide bar dim window not full screen (note 95), settings message/prompt layout (note 96). Test round: points 8 to 12 still to test (points 2-7 done; feedback notes 91-98)..
2. Posters (note 87): bigger, sharper, five sizes, store badge, default = background + poster only.
3. Button look (note 78) + pad keyboard look (user 2026-12-03): settings to change the keyboard's key colours, LED / glow colour, symbols and font, same as the button pictures; button pictures follow the plugged-in pad (Xbox, PlayStation, Nintendo, keyboard), recolourable, LED option. Picture first.
4. Games screen: banner hidden = games jump to the top (note 88).
5. Mega Hub + neon banner title (note 89). Picture first.
6. Game detail screen redesign (notes 85, 85b-d): Play only, info panel, picture strip, source badge.
7. Settings: new Add-ons section with two tabs (note 84).
8. Game Stream step two: Sunshine settings tab, PIN pairing, paired devices (notes 83, 84).
9. Retro cases per system and system picker (note 85d).
10. VR page (notes 80/82).
11. Mobile app with Remote tab (note 86, 86b).
12. Small leftovers: more key fields hidden, Bluetooth pairing in-app, Media screens, notification bell.

## Next up
1. Easynews tab polish (existing Easynews search now has its own menu entry), then Paste a link and My Library.
(DONE 2026-12-03, UNTESTED, green build 9ec7ec7: Media Home app shelf with Debrify/Stremio, own icons, full-screen launch, Download/Update, Add an app, Y remove; menu trimmed. Not done: Settings > Apps page, borderless full screen (it maximizes the window).)
2. (research, last) Where to watch via TMDB (own key, credit JustWatch on screen); check if provider pages play in the browser view (DRM untested).
3. Playback page in Settings, TV channels, own IPTV guide/favorites/recently watched (asked, unanswered).
1. New setup assistant: Games part, then Media part (Debrify style), then a short tour (controller mouse/keyboard) and free explore. Show a picture first.
2. Code check and cleanup pass (remove unused code, keep it neat).
