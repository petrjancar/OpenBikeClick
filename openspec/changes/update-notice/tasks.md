## 0. Design (design D10)

- [x] 0.1 Update the design canvas: the update notice at the bottom of the Status page (light and dark), the Updates section on Settings, and "Off" to the right of every switch.
- [x] 0.2 Developer step: check the canvas together with this proposal. Send back "approved", or what to change.
- [x] 0.3 Record the approved canvas version in `docs/ui-design/README.md`. Verify the version against the artifact's history.

## 1. Versions and releases in Core (design D1, D2)

- [x] 1.1 Tests first: `SemanticVersion` parsing (with and without `v`, build metadata, invalid forms) and ordering (numeric parts, pre-release before release, identifier rules, 0.10.0 after 0.9.0). Verify they fail.
- [x] 1.2 Tests first: `ReleaseList.Parse` (valid array, missing or non-string fields, non-https page URL, not an array) and `UpdateCheck.FindNewer` (drafts, pre-release switch, invalid tags, highest wins, final after its beta, running pre-release, up to date). Verify they fail.
- [x] 1.3 Implement `SemanticVersion`, `ReleaseInfo`, `AvailableUpdate`, `ReleaseList` and `UpdateCheck`. Verify the tests pass.
- [x] 1.4 Tests first, then `IReleaseFeed` and `GitHubReleaseFeed`: one GET to the releases URL with only the User-Agent and Accept headers and no body; a non-success status throws. Verify the tests pass.

## 2. Settings (design D6)

- [x] 2.1 Tests first: `JsonSettingsStore` saves and reads both switches, reads an older file and a damaged file with the defaults. Verify they fail, then add the switches to `AppSettings` and the store. Verify they pass.
- [x] 2.2 Tests first: `SettingsViewModel.CheckForUpdates` and `IncludePrereleases` are saved at once and raise their change notifications. Verify they fail, then implement. Verify they pass.

## 3. Check and notice (design D3, D4, D7)

- [x] 3.1 Tests first: `UpdateNoticeViewModel` (message for a release and a pre-release, View release opens the page and keeps the notice, shown once per run, closing). Verify they fail, then implement. Verify they pass.
- [x] 3.2 Tests first: `UpdateService` (checks off: the feed is never asked and "skipped" is logged; a newer release is posted to the UI thread; up to date shows nothing; any failure shows nothing and is logged; switches read once at the start of the check; the pretend version is compared). Verify they fail, then implement. Verify they pass.

## 4. App (design D2, D5, D6, D7)

- [ ] 4.1 Wire the feed, the service and the notice in `AppServices`, start the check after the runtime in `StartAsync`, and read `--pretend-version`.
- [ ] 4.2 Add the notice to `MainWindow` (grid row, InfoBar, notification event, close button name) and the Updates section to `SettingsPage`, as on the approved canvas. Build, run the app once with `--pretend-version 0.3.0`, and check with UI Automation that the notice and the switches are there with their names; then close the app.

## 5. Pre-release releases (design D8)

- [ ] 5.1 Tests first: new cases in `test-get-version.ps1`. Verify they fail.
- [ ] 5.2 Accept `-beta.N` tags in `get-version.ps1` and publish them with `--prerelease` in `release.yml`. Verify `test-get-version.ps1` passes, and check the workflow by reading it: the version reaches the installer build, the installer check and the publish step unchanged.

## 6. Docs (design D9)

- [ ] 6.1 Update README (Update, Privacy), CONTRIBUTING and `docs/git-workflow.md` (Releasing: pre-releases), and AGENTS.md (the release feed among the adapters).

## 7. Developer check

- [ ] 7.1 Developer step: start the app with `dotnet run --project src/OpenBikeClick.App -c Release -- --pretend-version 0.3.0`. Check that the notice "OpenBikeClick 0.4.0 is available." appears at the bottom, stays on Status, Devices and Settings, that "View release" opens the v0.4.0 page, that Narrator reads the notice once, and that closing it removes it. Then turn off "Check for updates…", start again with the same option, and check that no notice appears and the log file says the check was skipped. Send back "ok", or what differed.

## 8. Verify and open the pull request

- [ ] 8.1 Check that every commit builds and passes the tests: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Check the coverage gate.
- [ ] 8.2 Open the pull request `feat(update-notice): announce new releases`.

Outside the tracked tasks:

- Archive the change as the last commit of the pull request, after the developer's go-ahead: `openspec archive update-notice`.
- After merge: to see a pre-release end to end, the developer may approve the tag `v0.5.0-beta.1` once the version is 0.5.0.
