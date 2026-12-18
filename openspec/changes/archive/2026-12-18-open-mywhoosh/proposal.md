## Why

A rider starts two programs for every ride: OpenBikeClick and MyWhoosh. While the app waits for MyWhoosh, the Status page says what to do in MyWhoosh but gives no way to get there. Swift Click offers an "Open MyWhoosh" button on its dashboard, and the developer asked for the same on 16 December 2026.

## What Changes

- The MyWhoosh card on the Status page gets an "Open MyWhoosh" button, shown in every state of the card. It starts MyWhoosh.
- When the button has nothing to do, it stays in its place but is disabled, with the reason next to it: "MyWhoosh is running." while MyWhoosh runs, connected or not, and "MyWhoosh is not installed." when MyWhoosh from the Microsoft Store is missing.
- When MyWhoosh cannot be opened, a message bar says so and tells the rider to use the Start menu.
- The design canvas shows the button and gains the waiting, the not installed and the running state of the Status page in both themes. `docs/ui-design/README.md` records the approved version.
- README.md mentions the button, and its two screenshots are taken again.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `status-ui`: a new requirement for the Open MyWhoosh button, its disabled states and its failure message.

## Impact

- `src/OpenBikeClick.Presentation`: a new `IMyWhooshApp` interface, `StatusViewModel`.
- `src/OpenBikeClick.App`: an adapter that finds and starts the Store app and follows its start and end through Windows events, `StatusPage.xaml`, `AppServices`, and a check when the window is activated.
- `tests/OpenBikeClick.Presentation.Tests`: the button's state, the click and the failure message.
- No new dependency: the Windows Runtime and Win32 calls come from the packages the app already uses.
- No change to `src/OpenBikeClick.Core`, the settings file or the OpenBikeControl server.
