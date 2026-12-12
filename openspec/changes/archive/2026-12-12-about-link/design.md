# Design

## Context

- The About card in `SettingsPage.xaml` holds two text blocks: "OpenBikeClick" and `VersionLine` ("Version x.y.z · MIT licence"). The card above it has the "Open log folder" `HyperlinkButton`, bound to `SettingsViewModel.OpenLogFolderCommand`, which calls `IAppActions.OpenFolder`.
- `IAppActions` (Presentation) is how view models reach the shell; `AppActions` (App) implements it, for example `OpenBluetoothSettings` with `Launcher.LaunchUriAsync`. `SettingsViewModelTests` checks the calls through fake actions.
- WinParted's About dialog has the same kind of link, labelled with the repository address.

- The design approved in milestone 3 is the artifact linked from `docs/ui-design/README.md`. On 12 December 2026 it could not be found from this repository's tools, so a new design canvas was drawn from the app and its screenshots: [OpenBikeClick UI](https://claude.ai/artifact/MhLZWnygS3jHU4gG5vV36f), six artboards (Status, Devices and Settings, each light and dark), with the repository link in About.

## Goals / Non-Goals

**Goals:**
- One click from About to the project page, testable without the UI.

**Non-Goals:**
- Links to releases or issues, or an update check; the update notice is its own change.
- Changing the version or licence text.

## Decisions

### D1. The address lives in the view model, the shell opens it

`SettingsViewModel` gets `RepositoryAddress` (`github.com/petrjancar/OpenBikeClick`, the link text) and `OpenRepositoryCommand`, which calls a new `IAppActions.OpenWebPage(Uri)` with `https://github.com/petrjancar/OpenBikeClick`. `AppActions.OpenWebPage` calls `Launcher.LaunchUriAsync`, like `OpenBluetoothSettings`.

Alternative: `HyperlinkButton.NavigateUri` in XAML, with no code. Rejected: the address and the behaviour would have no test, and the project keeps such logic out of the XAML (testable by design). The command also matches "Open log folder" next to it.

### D2. The link in the card

Under the version line, a `HyperlinkButton` with `Content="{x:Bind ViewModel.RepositoryAddress}"` and `Command="{x:Bind ViewModel.OpenRepositoryCommand}"`, with the same `Margin="-12,0,0,0"` as "Open log folder", so its text lines up with the card's text. Its accessible name is its text; `AutomationProperties.HelpText` says "Opens the project page in your browser". A `HyperlinkButton` is in the tab order and responds to Enter and Space.

### D3. Tests

In `SettingsViewModelTests`, written before the code:
- the command asks the shell to open exactly `https://github.com/petrjancar/OpenBikeClick`;
- `RepositoryAddress` is `github.com/petrjancar/OpenBikeClick`, and the opened address is `https://` plus it, so the text and the target cannot drift apart.

The fake actions record `web <uri>`. Opening the browser is a developer step.

### D4. The design record

`docs/ui-design/README.md` gets a short section at the top: the current design is the canvas above, at the version the developer approves with this change; the milestone 3 artifact and the rest of the README stay as the record of the first approval. Later UI changes update the canvas first.

### D5. Commits

`docs: move the ui design to a new canvas` for the README, `feat(status-ui): link the repository from about` for the code and tests, then the archive. Branch `feat/about-link`.

## Risks / Trade-offs

- [The repository is renamed or moved] → GitHub redirects renamed repositories; the address is in one place with a test.
- [No default browser is set] → Windows asks which app to use; nothing in the app fails.
