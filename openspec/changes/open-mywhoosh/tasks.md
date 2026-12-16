## 1. Design

- [x] 1.1 Update the design canvas with the button in every state of the MyWhoosh card, and with the waiting, the not installed and the running state of the Status page, light and dark. Get the developer's approval and record the approved version in `docs/ui-design/README.md`. Commit `docs(status-ui): record the approved open mywhoosh design`.

## 2. Button

- [x] 2.1 Add `IMyWhooshApp` to the Presentation project and use it in `StatusViewModel` (design D1, D2, D3, D5, D6, D7). Write the tests first: the button is enabled when MyWhoosh is installed and not running, also while the firewall hint is shown; it is disabled with its text when MyWhoosh is not installed and while it runs, connected or not; it follows the interface's event when MyWhoosh starts, ends or is installed; two quick clicks open MyWhoosh once; a failure shows the message bar after the errors that are already there, and the next click or a connected client removes it. Verify the new tests fail without the change and pass with it.
- [x] 2.2 Add the adapter to the App project (D4, D5) with `SetWinEventHook` and `UnhookWinEvent` in `NativeMethods.txt`, register it, check again when the window is activated, and add the button and its text to the MyWhoosh card in `StatusPage.xaml`. Verify that the build has 0 warnings and all tests pass. Verify with UI Automation that the button is there and enabled while MyWhoosh is not running, and that the keyboard reaches it. Verify the not installed state by building once with an unknown package family, without committing it. Commit 2.1 and 2.2 together as `feat(status-ui): open mywhoosh from the status page`.
- [x] 2.3 Mention the button in README.md where it describes starting a ride. Commit `docs: mention the open mywhoosh button`.

## 3. Check and pull request

- [ ] 3.1 Developer step. Start the built app and compare the Status page with the canvas in the light and the dark theme. Then click "Open MyWhoosh":
  1. with MyWhoosh closed: it starts, and the button becomes disabled with "MyWhoosh is running.";
  2. twice quickly, with MyWhoosh closed: only one MyWhoosh starts;
  3. connect MyWhoosh: the button stays disabled with the same text;
  4. close MyWhoosh: the button is enabled again and the text is gone;
  5. start MyWhoosh from the Start menu with the OpenBikeClick window visible: the button becomes disabled.

  Send back "ok", or what differs.
- [ ] 3.2 Developer step, with the controller and MyWhoosh connected: take the README screenshots again in both themes with `docs/images/make-screenshots.ps1` (CONTRIBUTING.md, Screenshots). Commit `docs: update the readme screenshots`.
- [ ] 3.3 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(status-ui): open mywhoosh from the status page`, and verify `build-test`, `commit-messages` and `pr-title` pass.

Outside the tracked tasks:

- Archive the change with `openspec archive open-mywhoosh` as the last commit of the pull request, after the developer's go-ahead.
