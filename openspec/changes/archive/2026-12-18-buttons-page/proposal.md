## Why

The app assigns every button of the right-hand Zwift Click V2 to an action, but the only places that say which are the README and the live log. A rider who has just set the app up has to guess, or press each button and read the log. The developer asked on 16 December 2026 for a page that shows the controller and what each button does.

## What Changes

- A new page, **Buttons**, in the navigation pane below Status and Devices.
- The page shows our own drawing of the right-hand Click V2, traced from photos of the controller, with a label for each button: Y "Shift up", B "Shift down", Z "Steer left", A "Steer right", + "No action". Each label also names the button and how it acts: "one gear per press", "while held" or "not used".
- The labels come from the app's button assignment, so the page always shows what the app does.
- A line under the drawing says that the assignment is fixed and that the press that wakes a sleeping controller does not shift or steer.
- The page is an infographic only. Nothing on it can be changed, and it does not light up the button being pressed. Both may come with a later change.
- The design canvas shows the page in both themes and the new item in every page's navigation pane. `docs/ui-design/README.md` records the approved version.
- README.md mentions the page.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `status-ui`: the window's navigation pane gains Buttons, and a new requirement describes the Buttons page.

## Impact

- `src/OpenBikeClick.Presentation`: a new `ButtonsViewModel` with one row per button of the right-hand unit.
- `src/OpenBikeClick.App`: a new `ButtonsPage.xaml` with the drawing as XAML shapes, the navigation item in `MainWindow.xaml`, and the page in `MainWindow.xaml.cs` and `AppServices`.
- `tests/OpenBikeClick.Presentation.Tests`: the rows follow `ButtonAssignment` for every button.
- No change to `src/OpenBikeClick.Core`, the settings file or the OpenBikeControl server. No new dependency.
