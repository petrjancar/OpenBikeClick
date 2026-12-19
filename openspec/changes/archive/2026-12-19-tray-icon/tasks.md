## 1. Version and design

- [x] 1.1 Raise `VersionPrefix` in `src/OpenBikeClick.App/OpenBikeClick.App.csproj` to 0.7.1 and the example in `CONTRIBUTING.md` to `0.7.1-dev` (design D7). Verify that `.github/scripts/get-version.ps1` prints 0.7.1 and the build has 0 warnings. Commit `chore(distribution): set version 0.7.1`.
- [x] 1.2 Record the canvas version the developer approved (the General section on Settings, the icon and its menu, in both themes) in `docs/ui-design/README.md`. Verify that the recorded version is the one that was approved. Commit `docs(status-ui): record the approved notification area design`.

## 2. Setting

- [x] 2.1 Write the tests first (design D1): the switch is off by default; `JsonSettingsStore` saves and reads `keepRunningWhenClosed` both true and false; a file without it reads as off and keeps the controller, raw dump and update switches; a damaged file gives off. Verify that they fail without the change, then add the field and verify that they pass. Commit `feat(settings): remember whether to keep running when closed`.

## 3. Icon

- [x] 3.1 Write the tests first (design D2), with a fake icon: the icon is shown at start only when the setting is on; changing the setting shows and hides it at once; `ShouldHideOnClose` is true only with the setting on and the icon shown, and tries a refused icon once more; Open shows the window; Quit quits; `SettingsService.Changed` is raised after every update; `SettingsViewModel` saves the switch at once. Verify that they fail without the change, then add `INotificationAreaIcon`, `NotificationAreaController`, the event and the property, and verify that they pass and the build has 0 warnings. Commit `feat(notification-area): decide when to hide the window`.
- [x] 3.2 Add the Windows adapter and its menu, and wire it into `App`, `MainWindow`, `Program` and `SettingsPage.xaml` (design D3, D4, D5). Verify with UI Automation on the built app, with the developer's OpenBikeClick closed and the settings file backed up and restored: the General section is first with its switch off; closing the window then ends the process; with the switch on, closing the window hides it while the process and the OBC port stay; starting the app again shows the window and leaves one process; Open and Quit work; after Quit the process is gone. Take screenshots of the Settings page and of the menu in both themes and compare them with the canvas. Commit `feat(notification-area): keep running as an icon next to the clock`.
- [x] 3.3 Describe the switch in README.md: in Features, how to drag the icon out of the hidden icons, and quitting the app from the icon before an update. Commit `docs: describe the notification area icon`.

## 4. Installer

- [x] 4.1 Override the two messages in `installer/OpenBikeClick.iss` (design D6). Verify that the installer builds and that its message shows the new text while the app runs, without installing anything (choose Cancel). Commit `feat(distribution): say how to quit the app from its icon`.

## 5. Check and pull request

- [x] 5.1 Developer step. Start the built app with your Zwift Click V2 and MyWhoosh, and then:
  1. close the window with the switch off: the app quits as before;
  2. start it again, turn on "Keep running when the window is closed" in Settings, and find the icon next to the clock or behind the arrow;
  3. close the window during a ride: Y, B, Z and A still work in MyWhoosh;
  4. click the icon with the left button: the window opens in front, and the log shows the presses made meanwhile;
  5. close the window again and start OpenBikeClick from the Start menu: the same window opens;
  6. right-click the icon: the menu shows Open and Quit in the colours of your theme; try both;
  7. with the window hidden, put the PC to sleep and wake it: the controller reconnects after a press;
  8. with the window hidden, sign out of Windows: nothing blocks the sign-out.

  Send back "ok", or what differs.
- [x] 5.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(notification-area): keep running next to the clock`, and verify that `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive tray-icon` as the last commit of the pull request, after the developer's go-ahead.
