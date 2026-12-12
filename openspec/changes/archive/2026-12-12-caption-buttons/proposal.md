# Proposal

## Why

In dark mode the window's caption buttons (minimize, maximize, close) keep their light-mode colours: their symbols are dark grey on a dark background, and the hover background is white. They are also 32 px tall in a 40 px title bar, so they sit at the top of it. The developer found this on the Status page on 12 December 2026, and the README shows only a light screenshot until it is fixed.

## What Changes

- The caption buttons follow the app's theme, light or dark, and change with it when Windows switches mode while the app is open.
- The title bar becomes 48 px tall, and the caption buttons fill its height, like other Windows 11 apps with a navigation pane.
- The README shows the Status page in the reader's theme: a dark screenshot next to the light one, chosen by a `<picture>` element. Both are retaken, because the title bar changes in both themes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `status-ui`: a new requirement that the title bar and its caption buttons follow the app's theme and have the same height.

## Impact

- `src/OpenBikeClick.App/MainWindow.xaml` and `MainWindow.xaml.cs` (the title bar).
- `README.md`, `CONTRIBUTING.md` (Screenshots), `docs/images/screenshot-light.png` and a new `docs/images/screenshot-dark.png`.
- No change to Core, Presentation, settings, the installer or CI.
