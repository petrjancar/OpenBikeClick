# Proposal

## Why

The About card on the Settings page shows only the name, the version and the licence. A rider who wants the latest release, the instructions or a place to report a problem has to find the project on GitHub by name. WinParted, by the same author, links its repository from About.

## What Changes

- The About card gets a link labelled `github.com/petrjancar/OpenBikeClick` that opens https://github.com/petrjancar/OpenBikeClick in the default browser.
- The link is reachable with the keyboard and has an accessible name, like the "Open log folder" link above it.
- The UI design moves to a new design canvas, [OpenBikeClick UI](https://claude.ai/artifact/MhLZWnygS3jHU4gG5vV36f), drawn from the app as it is now (Status, Devices and Settings, light and dark) with the link in About. The milestone 3 artifact can no longer be opened from the development tools, so it stays only as the record of the first approval. `docs/ui-design/README.md` names the canvas and the version the developer approves.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `status-ui`: the "Settings page" requirement also shows the repository link in About.

## Impact

- `src/OpenBikeClick.Presentation/SettingsViewModel.cs` and `IAppActions.cs` (a command and the address), `src/OpenBikeClick.App/AppServices.cs` (opening a web page), `src/OpenBikeClick.App/SettingsPage.xaml` (the link).
- `tests/OpenBikeClick.Presentation.Tests/SettingsViewModelTests.cs` and its fake actions.
- `docs/ui-design/README.md` (the current design).
- No change to Core, settings, the installer or CI. The app still makes no network request itself; the browser opens the page.
