# Mega Hub+ Windows installer redesign

A separate design track for Clyde. These captures show the Windows setup wizard in version 0.1.202.

## Visual direction

Use a charcoal frame, bright white text, and electric blue for the main action. Use green for completed steps and reserve red for errors. Use plain white Mega Hub lettering and a green plus in the installer header. Keep the current step visible and give each screen one clear primary action.

- **Install location** — Show the selected folder, a clear Browse button, and required disk space.
- **Setup options** — Present the desktop shortcut as a labeled checkbox with a short description.
- **Review and warnings** — Set aside space for approved warning copy before installation, alongside a summary of the chosen options. Warning text will be supplied separately.
- **Installing** — Show current activity and progress. Show a percentage only when setup can report it accurately, and keep Cancel available where supported.
- **Completion** — Confirm success and show the available next actions. Give errors a clear recovery path and preserve keyboard navigation through the wizard.

## Current screenshots

- [Install location](references/01-install-location.png)
- [Desktop shortcut](references/02-desktop-shortcut.png)
- [Desktop shortcut, second capture](references/03-desktop-shortcut-second-capture.png)
- [Installation progress](references/04-install-progress.png)

The screenshots are cropped to the setup window, and local user paths are shown using the generic Windows environment variable.

## Concept preview

![Redesigned install location screen](installer-concept.png)

This preview illustrates the dashboard and step layout. Review any future warning copy before wiring it into [the Inno Setup script](../../installer/MegaHubPlus.iss).
