# Mega Hub larger update — status (Nov 2, 2026)

## Included in this source package
- Retains Update Test 02 source foundation and previous UI.
- Shell lockdown no longer treats Windows Snipping Tool / ScreenClippingHost as prohibited windows; avoids focus stealing and repeated alerts while taking screenshots.
- `Update-Installed-MegaHub.cmd`: Windows-only **in-place** update helper. Builds self-contained win-x64 and copies into a stable `%LOCALAPPDATA%\MegaHub\App` folder. Creates one Start Menu launcher. Requires .NET SDK to build; close Mega Hub first. Existing separate ZIP builds remain supported. This is **not** a background automatic updater and does not download from the internet.

## Not implemented / still needs work
- Controller virtual mouse and D-pad/input ownership conflict in external Windows Settings and other apps.
- Screenshot overlay regression tests in Windows Shell Mode and Light Mode.
- Better Guide overlay, app close/resume, and controller file picker.
- Full quick volume/audio output/input selection including controller microphone.
- Setup simplification, controller scrolling, final Guide Tour.
- Automatic text field detection/keyboard in external apps.
- Playnite Desktop/Fullscreen input handoff.
- Quick Wi-Fi/Bluetooth popovers, VPN workflows, weather/news.
- Notification panel sizing, deduplication beyond screenshot overlay filtering.
- End-user automatic updates from signed hosted releases, rollback, update verification.

## Testing
1. Back up the working screenshot-update build and user settings.
2. Extract source into a stable development folder on Windows.
3. Run `Update-Installed-MegaHub.cmd` (requires .NET SDK). It writes `update-build-log.txt` on failure.
4. Test Light mode first, screenshot in Windows Sound Settings, controller behavior, notifications.
5. Do not enable Shell Mode until Light mode is confirmed.

Not compiled or Windows-tested in this environment. Do not overwrite the known-good app until tested.
