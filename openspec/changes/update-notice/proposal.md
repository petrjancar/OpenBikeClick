## Why

Riders learn about a new version only by watching the GitHub releases page, so most keep an old one. The developer wants OpenBikeClick to tell them, the way WinParted does: a quiet notice with a link to the release, two switches in Settings, and nothing downloaded or installed by the app. Pre-releases are needed too, so that a new version can be tried by riders who ask for it before everyone gets it.

## What Changes

- **Update check at startup:** when it is on (the default), the app asks the GitHub Releases API once per start, in the background, for this repository's releases. It compares the newest eligible one with its own version by Semantic Versioning. Drafts never count; pre-releases count only when "Include pre-releases" is on. Any failure shows nothing and is written to the log file.
- **Notice:** a newer release is announced by a message bar at the bottom of the window, below every page: "OpenBikeClick 0.5.0 is available." (with "This is a pre-release." for one), a "View release" button that opens the release page in the default browser, and a close button. It takes no focus, is announced once to screen readers, and stays closed until the next start.
- **Settings:** a new "Updates" section on the Settings page with "Check for updates when OpenBikeClick starts" (on by default) and "Include pre-releases" (off by default, unavailable while checks are off), and a line on what is sent. Both are saved at once and apply from the next start. With checks off the app contacts no server.
- **Pre-release releases:** a tag `vX.Y.Z-beta.N` (for example `v0.5.0-beta.1`, where X.Y.Z is the project's version) publishes a GitHub Release marked as a pre-release with `OpenBikeClick-X.Y.Z-beta.N-setup.exe`. Tags `vX.Y.Z` work as before.
- **BREAKING (for the `distribution` spec only):** "No automatic updates" becomes "No automatic installs": the app may now contact GitHub to look for a new version, but still never downloads or installs one.
- **Docs:** the README's Update and Privacy sections, CONTRIBUTING and `docs/git-workflow.md` (Releasing: pre-releases), and the UI design canvas with the notice and the Updates section.
- **Developer option:** `--pretend-version X.Y.Z` makes the app compare against that version instead of its own, so the notice can be checked by hand.

## Capabilities

### New Capabilities

- `update-notice`: looking for a newer release at startup, choosing the eligible one, the notice and its link, the update switches, and what the check sends.

### Modified Capabilities

- `distribution`: release tags may be `vX.Y.Z-beta.N`, published as pre-releases; "No automatic updates" becomes "No automatic installs".
- `settings`: the settings also hold the two update switches, with their defaults when the file is missing or damaged.
- `status-ui`: the Settings page also shows the Updates section.

## Impact

- **Core:** new `Updates` folder: Semantic Version parsing and ordering, reading the Releases API's JSON, choosing the newer release (pure functions), the release feed interface and its HTTP adapter. `AppSettings` and `JsonSettingsStore` gain the two switches.
- **Presentation:** the check's orchestration and the notice's view model; `SettingsViewModel` gains the switches.
- **App:** wiring in `AppServices`, the notice in `MainWindow`, the Updates section on `SettingsPage`, the `--pretend-version` option.
- **CI:** `get-version.ps1` and its tests accept `-beta.N` tags; `release.yml` marks such releases as pre-releases.
- **Network:** one HTTPS request to `api.github.com` per start while checks are on. No new packages.
- **Docs and design:** README, CONTRIBUTING, `docs/git-workflow.md`, `docs/ui-design/README.md` (new approved canvas version), AGENTS.md (the release feed among the adapters).
