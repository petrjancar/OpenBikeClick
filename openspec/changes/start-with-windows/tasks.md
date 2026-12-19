## 1. Design

- [x] 1.1 Record the canvas version the developer approved (the switch "Start with Windows" in General, in both themes) in `docs/ui-design/README.md`. Verify that the recorded version is the one that was approved. Commit `docs(status-ui): record the approved start with windows design`.

## 2. Switch

- [x] 2.1 Write the tests first (design D2), with a fake entry: every row of the table in D2; turning on writes the quoted path with `--startup` and clears Windows' block; turning off removes both; a refused change logs a warning and the switch shows the state read back; reading again picks up a change made in Windows. Verify that they fail without the change, then add `IStartupEntry` with its registry adapter, `StartupSwitch` and the property of `SettingsViewModel`, and verify that they pass and the build has 0 warnings. Commit `feat(start-with-windows): decide when windows starts the app`.
- [x] 2.2 Write the tests for `ShouldStartHidden` first (design D3): hidden only when Windows started the app, the setting is on and the icon is shown. Then add the row in `SettingsPage.xaml`, the `--startup` start, the quiet second launch (D4) and the icon that waits for the taskbar. Verify with UI Automation on the built app, with the developer's OpenBikeClick closed, and the settings file and both registry values backed up and restored: the switch is off at first; turning it on and off writes and removes the value; a `StartupApproved` value that blocks the app shows as off after returning to the page; a start with `--startup` shows only the icon with "Keep running" on and the window with it off; a second start with `--startup` leaves a hidden window hidden. Compare screenshots in both themes with the canvas. Commit `feat(start-with-windows): start with windows from settings`.
- [x] 2.3 Describe the switch in README.md, with the hint about "Connect when the app starts". Commit `docs: describe starting with windows`.
- [x] 2.4 Shorten the captions on the Settings page with the developer's wording, on the canvas first: "Keep running when the window is closed", "Start with Windows" and "Raw BLE dump"; remove the line about what the update check sends, which the README keeps. Record the new canvas version. Verify that the built page matches the canvas and that all tests pass. Commit `feat(status-ui): shorten the captions in settings`.

## 3. Installer

- [ ] 3.1 Extend `installer/test-installer.ps1` first: a first install creates no `Run` value; an existing one survives an install over it; uninstalling removes it and its `StartupApproved` value. Then add the `[Registry]` entries (design D5). Verify that the installer builds locally and that the check passes in CI, because it must not run for a Windows user who has the app installed. Commit `feat(distribution): remove the startup entry when uninstalling`.

## 4. Check and pull request

- [x] 4.1 Developer step. Start the built app and, in Settings:
  1. check that "Start with Windows" is off, turn it on together with "Keep running when the window is closed", quit the app, sign out of Windows and in again: only the icon appears, and a click on it opens the window;
  2. with MyWhoosh and the Zwift Click V2, check that shifting works without opening the window;
  3. turn "Keep running when the window is closed" off, sign out and in: the window opens;
  4. turn OpenBikeClick off under Startup apps in Windows Settings and return to the app's Settings page: the switch shows Off; turn it on and check that Windows Settings shows it as on;
  5. turn the switch off, sign out and in: the app does not start.

  Send back "ok", or what differs.
- [ ] 4.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(start-with-windows): start the app with windows`, and verify that `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive start-with-windows` as the last commit of the pull request, after the developer's go-ahead.
- After the merge, release 1.0.0: a pull request `chore(distribution): set version 1.0.0`, then the tag `v1.0.0` with the developer's approval.
