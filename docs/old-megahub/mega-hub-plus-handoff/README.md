# Mega Hub Plus development handoff

**Status:** The Game Row and full game page are working browser prototypes. Their Windows implementation is pending. Keep the Dashboard as an available layout.

- [Open the private interactive preview](https://mega-hub-plus-game-row-preview.mereaccordion128.chatgpt.site/) using the owner's ChatGPT account. The written spec below can be used without access to the preview.
- [Windows implementation repository](https://github.com/jjrussellite28-art/Mega-hub-). Mega Hub Plus uses C# and Avalonia. These notes live in this private repository in a separate folder for Mega Hub Plus.

## Product direction

**Mega Hub Plus** is an original Windows launcher that lets you manage your games at the desk and use your PC like a console from the couch.

| Area | Direction |
|---|---|
| Couch experience | Use CouchHUD as a visual and interaction reference. Build controller-first navigation, a strong fullscreen layout, and original Mega Hub Plus styling. |
| Game library | Use Playnite as the feature reference. Bring storefront and emulator games into one library, with artwork, search, favorites, playtime, and per-game launch settings. Keep room for themes and extensions. |
| Media | Add a controller-friendly Media area after the game experience is solid. Evaluate Stremio-style add-ons, Debrify-style browsing, and a YouTube entry through supported playback and integration options. Decide whether Mega Hub Plus opens Mega Media or integrates particular features before adding another media player. |

**Build priority:** Finish the Windows Game Row and game page first. Then expand library imports and game management. Treat media integrations as later work.

**Ownership:** Write original app code and use the reference apps for ideas. Record the source and license of any dependency or artwork we ship and check the terms for each connected service. The Windows repository currently includes GPL-3.0. Review ownership and release licensing with the owner before choosing different terms for future releases. [Current Windows repo license](https://github.com/jjrussellite28-art/Mega-hub-/blob/main/LICENSE) · [GNU GPL FAQ](https://www.gnu.org/licenses/gpl-faq.html)

## Beta 0.1 · First tester release

**Goal:** Give people a Windows build they can use to try the couch launcher and tell the owner whether they would use it again. The first group can be small so feedback is easy to follow.

### Before inviting testers

- [ ] Build the approved Game Row and full game page into the Windows app. Test artwork fit, the empty library, and games with missing artwork.
- [ ] On a real Windows PC, complete the first-run flow in App Mode. Find an installed Steam game, open its game page, launch it, exit the game, and return to Mega Hub Plus.
- [ ] Repeat the browse, launch, and return flow with a physical controller. Check back navigation and confirm testers can get back to the Windows desktop.
- [ ] Try the installer or release ZIP on a fresh Windows setup. Write short release notes with supported game sources, controls, known issues, and a link for feedback. List Epic, GOG, and other sources as supported only after testing them.

Keep Beta 0.1 focused on the game launcher. Media integrations, broader imports, and add-ons can follow based on tester interest and the owner's priorities.

### Ask testers

1. Could you find and launch a game without getting stuck? If something failed, which step, Windows version, controller, and game store were you using?
2. Would you use Mega Hub Plus again on your TV or PC? What made you want to keep using it or stop?
3. What one change would make the biggest difference for you?

Record the feedback link in the release notes and use the shared handoff to track fixes and ideas. Beta 0.1 is a release target. the owner decides when to invite testers and publish the build.

## How the owner, ChatGPT, and Clyde can work together

1. Open this file before changing Mega Hub Plus. During a design task, update the spec and preview link here when the design changes.
2. When the owner asks Clyde to build a design, Clyde can read this file from GitHub and use the Windows repository for the implementation. Use CouchHUD as a visual reference and write original code.
3. After the work, add a short update here with the date, the change, the commit or PR link, and which Windows or controller checks ran. Leave open questions here for the next session. Each assistant reads the latest version when it has GitHub access.
4. Keep the handoff small. Commit Markdown and links here. Keep preview ZIPs, executables, and large game artwork out of this folder.

## Latest notes

- 2026-11-27 · ChatGPT · Browser preview updated with the full-window game page, artwork fit, keyboard navigation, and focus restoration. Native Windows launch and physical controller tests are pending.

## Backgrounds by screen

- **Settings, Search, and other default screens:** Use a dark space-like atmosphere with deep navy, bright blue accents, and subtle green and red glows. Use gradients without stars. Keep the CouchHUD-inspired colors and controller focus cues visible.
- **Games and individual game pages:** Let the selected game's artwork supply the color and atmosphere. Keep the delayed reveal in the game row and the immediate reveal on the game page. Where no landscape art exists, use a quiet backdrop with the game title and an optional contained cover.
- **Steam Hero fit:** Use one shared artwork-fit policy for the game row and game page, including art loaded asynchronously from an optional provider. Default to **Show whole picture** using Avalonia `Stretch.Uniform`, with a dark gradient behind it to fill the TV. Offer **Fill screen (crop edges)** as a per-game option using `Stretch.UniformToFill`. Use the original aspect ratio for foreground artwork in both modes. Keep portrait covers in their own tile instead of using them as landscape wallpaper. [Steam library artwork specs](https://partner.steamgames.com/doc/store/assets/libraryassets) · [Avalonia image stretch modes](https://docs.avaloniaui.net/docs/how-to/image-how-to)
- **Background timing:** Switch the screen backdrop immediately on entry to Settings, Search, or a game page. On the game row, keep the two-second preview dwell for hover and directional focus. For a deliberate click or tap, reveal the selected game's artwork immediately. Decode local artwork off the UI thread where practical and keep a cached bitmap for the active game. Use the correct screen's fallback while artwork loads. Cancel or ignore older requests when selection or screen changes, and recheck the current selection when the app becomes active again. Older requests should never overwrite a newer game or screen.
- **Beta 0.1 timing check:** Change games quickly, open a game during the hover delay, switch between Games, Settings, and Search, then Alt+Tab out and back on a real Windows PC. Verify that the new screen changes immediately, that artwork matches the active selection, and that late or missing art leaves the correct fallback visible.
- **Beta 0.1 check:** Open LEGO Batman and another game with a wide Steam hero on a 16:9 TV. Check both the selected game background and the page that opens when you select it. Test for stretched characters, overly tight crops, and portrait-only or missing artwork. Check Settings and Search separately for the space palette.

## What to build

| Region | Native Avalonia implementation |
|---|---|
| Backdrop | Two image layers behind the UI. Fade the newly revealed layer in over 320 ms. Put the navy tint and fade masks above the art. |
| Header | Mega Hub Plus brand on the left and the current mode on the right. Keep the shell's current Settings, Library and Search routes available. |
| Games | One horizontally scrolling row. Use 2:3 covers at roughly 130 × 195 DIP for a 1366-wide TV layout. Use a stable border and glow for selection so the other cards stay in place. |
| Selection | Left/Right, D-pad and pointer hover select the tile immediately and update the title. Hold the selection for 2,000 ms to show its background. A fast move cancels the older reveal. |
| Game page | Click, Enter, or controller A opens a full-window game page. Use bright artwork with a soft navy scrim behind the title and overview on the left. Put **Play**, **Settings**, and **Info** directly under that overview. Reveal the artwork immediately. Esc or B returns focus to the same game. |
| Play | Call the existing `MainWindow.LaunchGame(Game)` flow and surface its error when it returns false. |
| Settings | Offer per-game background fit and, if adding manual art, **Choose background**. Keep edits in the app's settings with a persistent game identity, such as the Steam ID or the store ID plus source. |
| Info | Reuse the metadata loading and details from the existing `GameView`. Let Info expand a panel below the buttons with the developer, PC release date, and any other metadata that is actually available. |
| Palette | Deep navy `#07111E`, bright blue `#69B8FF`, teal green `#84E0C7`, and warm red `#FFAD9F`. Use soft radial gradients for the blue, green, and red atmosphere. |

Keep the selected game and the revealed game separate. While the timer is running, the title follows selection and the background stays where it was. Capture the selected game when opening its page. Hide the browse UI while the page is open. Restore the same game and row scroll position on Back. While the page is open, route arrows and D-pad through Back, Play, Settings, Info, and the artwork-fit control when it is visible.

## Reuse the Windows game page route

Route the selected game through `ConsoleRowLook.OpenGame` and `MainWindow.ShowGame`, then extend or style the existing `GameView` to match the HTML. Render the same selected game on both views. Keep the Play callback wired to `MainWindow.LaunchGame`. The browser Full screen button is for testing this prototype. In Avalonia, use the window's existing fullscreen and Couch Mode handling.

## Copyable selection controller

Put this in `src/GameRowReveal.cs` inside the Windows project. Create it on the Avalonia UI thread and dispose it when the row detaches. The drawing callback should reuse the two image layers instead of recreating the view.

```csharp
using Avalonia.Threading;

namespace MegaHubPlus;

internal sealed class GameRowReveal : IDisposable
{
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly Action<Game> paintSelection;
    readonly Action<Game> paintBackdrop;
    Game? revealed;

    public Game? Selected { get; private set; }

    public GameRowReveal(Action<Game> paintSelection, Action<Game> paintBackdrop)
    {
        this.paintSelection = paintSelection;
        this.paintBackdrop = paintBackdrop;
        timer.Tick += OnTick;
    }

    public void Select(Game game, bool immediately = false)
    {
        if (Equals(Selected, game))
        {
            if (immediately) RevealNow();
            return;
        }

        timer.Stop();
        Selected = game;
        paintSelection(game);
        if (immediately) RevealNow();
        else if (!Equals(revealed, game)) timer.Start();
    }

    void OnTick(object? sender, EventArgs e) => RevealNow();

    public void RevealNow()
    {
        timer.Stop();
        if (Selected is not { } game || Equals(revealed, game)) return;
        revealed = game;
        paintBackdrop(game);
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= OnTick;
    }
}
```

On first load, call `Select(firstGame, immediately: true)` if the library has a game. Select from the same `GameLibrary.Games` list as the Dashboard. Before showing the game page call `RevealNow()`. If the backdrop callback starts asynchronous loading, add a cancellation token or increment a request number and check both that number and the current game before committing the image. Regional keys, click and controller routes should all call the same selection methods.

## Artwork without an IGDB key

1. **Cover and background are separate assets.** The cover is drawn in the tile with `Stretch.Uniform`. For the background, use a local file the user chose, then a local Steam `Game.HeroPath`, then any already-cached landscape image from configured optional providers. The existing Steam scan already looks in Steam's local library cache. If there is no landscape art, the color gradients and game title should still work. A portrait cover can be used as a contained thumbnail.
2. **Default to Show whole picture.** Place the landscape art in a broad image layer with `Stretch.Uniform`. Behind it, show the dark gradient to fill unused space. Add **Fill screen (crop edges)** using `Stretch.UniformToFill`. The HTML applies a feathered mask to the contained artwork. In Avalonia, apply opacity masks to an image sized to its aspect ratio, or nest a horizontal and vertical mask. Avoid `Stretch.Fill` for both artwork options. Steam library heroes can be very wide, so filling a 16:9 view can crop characters and logos from the sides.
3. **Use cached results locally.** Resolve paths from the selected game and the existing providers. Do image fetches or local metadata fallback outside the selection timer. Cache fetched art by store/game ID, and refresh the UI only if the result still matches the relevant selection. Keep optional provider credentials out of HTML, Git, and logs.
4. **If the owner wants IGDB**, register a Confidential app in the Twitch Developer Console with two-factor authentication enabled. Put its Client ID and Client Secret into Mega Hub Plus's existing Add-ons & Plugins settings. Playnite ships an IGDB metadata plugin by default. The Game Row can work from local and manually supplied art before a direct IGDB integration is configured.

If you want to try the current Windows build first, **Settings → Appearance → Wallpaper → Show whole picture** is already an option in the existing Library layout. **Tile shape → 2:3 Steam poster** matches the Steam poster ratio.

## Acceptance checks

- Focus LEGO Batman, then move across two games within two seconds. Only the last game should reveal its artwork. Its title and tile border should update immediately.
- Open a game page before its delay finishes. The page, actions, and backdrop should all use that game. Press B to return to the same tile without launching.
- Switch between **Show whole picture** and **Fill screen (crop edges)**. Check a very wide Steam hero and a vertical cover at 16:9. Neither image should stretch.
- Start with an empty library, then test with a game that has no hero and with both metadata keys blank. Verify that the game list and Play still work.
- Make sure existing users can select the Dashboard and that it still launches games through the same code.

Sources: [Steamworks library assets](https://partner.steamgames.com/doc/store/assets/libraryassets) · [Playnite metadata extensions](https://api.playnite.link/docs/manual/features/extensionsSupport/installingExtensions.html) · [IGDB developer setup](https://api-docs.igdb.com/#getting-started)
