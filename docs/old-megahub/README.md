# MegaHub — beta 0.1

MegaHub is a home screen for your Windows PC that you can drive from a couch with a game
controller or from a desk with a keyboard and mouse. It is written from scratch in
**C# (.NET 8, WPF)**. It opens either as a normal window ("Light mode") or filling the whole
screen as a replacement for the desktop ("Shell mode"), and you can switch to the regular Windows
desktop and back at any time.

> **Honest status:** this is the first version, and it has **not been compiled or run yet**.
> It was written without access to a Windows machine or the .NET tools, and checked by reading
> and syntax-checking only. Expect a few build errors or small bugs on the first try. That's
> normal; send me the errors and we fix them together.

---

## 1. Try it (about 20 minutes, mostly waiting for downloads)

1. Install **Visual Studio Community** (free). In the installer tick **".NET desktop development"**.
2. Copy this whole `MegaHub` folder onto the PC and double-click **`MegaHub.sln`**.
3. At the top of Visual Studio, set the start project to **MegaHub.App** and press **F5**.
   - If you see red error lines, copy them and send them to me.
4. For a double-clickable version, run **`Build-Release.cmd`**. It creates a `publish` folder with
   `Run-Light.cmd` and `Run-Shell.cmd` inside. (Running the published version needs the
   ".NET 8 Desktop Runtime", which Visual Studio installs for you.)

**Start with Light mode.** Only try Shell mode after Light mode works.

## 2. How to use it

| Action | Controller | Keyboard |
|---|---|---|
| Move | D-pad or left stick | Arrow keys |
| Select | **A** | Enter / Space / double-click |
| Back | **B** | Esc / Backspace |
| Home screen | **X** | Home |
| Notifications | **Y** | F1 |
| Settings | **Start** | F2 |

### The "escape hatch" (the way out, always)
- **Ctrl + Alt + F12** on the keyboard: switch between MegaHub and the Windows desktop (works from any program).
- **Hold LB + RB + Back + Start for 3 seconds** on the controller: go to the desktop.
- **Guide button, or hold Back + Start for 1.5 seconds:** bring MegaHub to the front (for example, to leave a game).
- On the desktop, a small **"Return to MegaHub"** button sits in the bottom-right corner.
- **Ctrl + Alt + Delete → Task Manager** always works, no matter what.

## 3. Light mode vs Shell mode

| | Light mode | Shell mode |
|---|---|---|
| Window | Normal, resizable, in the taskbar | Full screen, always on top, no title bar |
| Key lock (Win key, Alt+Tab) | Never | Optional (turn on in Settings) |
| Best for | Testing, everyday use | Using the PC from across the room |

Start in a mode with `MegaHub.exe --light` or `MegaHub.exe --shell`, or pick one in **Settings → Start mode**.
You can switch live in **Settings → Switch to Shell/Light mode**.

**Desktop switch:** *Power & System → Windows Desktop* (or the escape hatch). MegaHub hides and the real
Windows desktop shows. Use the "Return to MegaHub" button, Ctrl+Alt+F12, or the controller gesture to come back.

## 4. Making MegaHub the real Windows shell (do this LAST)

Run `Enable-ShellMode.cmd` from the `publish` folder. It makes Windows start MegaHub **instead of the
desktop** the next time *you* sign in (only your Windows user; it asks you to type YES first).
MegaHub then starts Explorer on demand when you choose "Windows Desktop" and stops it again when you return.

- **Undo:** run `Disable-ShellMode.cmd`. If you can't reach it: Ctrl+Alt+Delete → Task Manager →
  Run new task → `cmd` → `reg delete "HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /f`
- If MegaHub crashes or is closed, it automatically starts Explorer so you never see a blank screen.
- This is the part most likely to need fixes. You said the PC is disposable, which is exactly right for it.
- Tip: create a **second Windows user** for shell mode, so your main account always keeps its desktop.

## 5. Adding your own stuff

- **Steam games** show up automatically under *Steam Games* (MegaHub reads Steam's local files).
- **Any program or link:** *My Apps → Edit this list* opens `myapps.json` in Notepad. Add an entry like:
  ```json
  { "Name": "My Game", "Target": "C:\\Games\\MyGame\\game.exe", "Subtitle": "Mine" }
  ```
  Links work too (`https://...`, `steam://...`). Programs can be written in any language.
- **Everything in your Start menu** is under *Apps*.
- **Your own modules (your other projects):** see below.

## 6. How other projects plug in (modules)

Everything on the Home screen is a *module*: a class implementing `IModule`
(`src/MegaHub.Contracts`). The built-in ones (Steam, Apps, My Apps, Power) use exactly the same
interface as a plug-in would, so your other products can become modules too.

To make one: copy `src/MegaHub.SampleModule`, rename it, change the tiles, build it, and put the
DLL in the **`Modules`** folder next to `MegaHub.exe` (or in `%AppData%\MegaHub\Modules`), then restart
MegaHub. Modules can also just *launch* separate programs, which can be in any language.

> Only put DLLs in the Modules folder that you built or fully trust. They run with your permissions.

## 7. Project map

```
MegaHub.sln
Build-Release.cmd          builds the double-clickable version into "publish"
scripts/                   Run-Light, Run-Shell, Enable/Disable-ShellMode
src/MegaHub.Contracts/      the small "handshake" every module uses (IModule, TileInfo...)
src/MegaHub.App/            the shell itself
  MainWindow.xaml(.cs)     the screen: notification bar, tile grid, button hints, navigation
  Services/                controller input, modes + desktop switch, hotkeys, key lock,
                           launcher, notifications, safety net, module loader, settings, log
  Modules/                 Steam, Start-menu apps, My Apps, Power & System, Coming Soon
  Native/NativeMethods.cs  every direct call into Windows, in one file
src/MegaHub.SampleModule/   a tiny plug-in example
```

Files MegaHub creates: `%AppData%\MegaHub\` → `log.txt` (what happened, great for debugging),
`settings.json`, `myapps.json`.

## 8. Not built yet (ideas for later)

- Controller-as-mouse for programs that don't support controllers
- HDMI-CEC (needs a USB CEC adapter) and waking the PC from a controller
- On-screen keyboard, volume/brightness controls, Wi-Fi/Bluetooth pickers
- Remote play / console modules
- Faster boot tuning, custom wallpapers and themes (colors live in `App.xaml`)
- Per-game artwork beyond Steam, recently played row

## 9. Originality and licensing notes

- All code here was written from scratch for this project. No code from any other project
  (including the repository you showed me) was read, copied, or adapted.
- Third-party libraries used: **none**. Only .NET itself and Windows' own interfaces (XInput for controllers,
  Win32 for windows and hotkeys). One XInput detail, the unofficial function number used to read the Guide
  button, is widely documented and used by many programs.
- "Steam", "Xbox", "PlayStation" and similar names are trademarks of their owners. MegaHub only launches
  their programs through normal links; don't use their logos as part of your own branding.
- Before you publish under the name "MegaHub", do a quick search to make sure no other app or company
  already uses it, and keep this project's code separate from your earlier project of the same name.
  Also pick a license you like for your own code, for example MIT.
- I'm not a lawyer; if this becomes a paid product, get a quick legal check.
