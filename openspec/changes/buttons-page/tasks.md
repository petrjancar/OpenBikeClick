## 1. Design

- [x] 1.1 Update the design canvas with the Buttons page in the light and the dark theme, and with the Buttons item in the navigation pane of every page. Get the developer's approval and record the approved version in `docs/ui-design/README.md`. Commit `docs(status-ui): record the approved buttons page design`.

## 2. Page

- [x] 2.1 Add `ButtonsViewModel` to the Presentation project (design D2). Write the tests first: there is one row for each of Y, Z, A, B and +, in that order; each row's label and detail line match the table of D2 for the action `ButtonAssignment.ActionFor` gives its button; every `ButtonAction` value has a name and a detail. Verify the new tests fail without the change and pass with it.
- [x] 2.2 Add `ButtonsPage.xaml` to the App project with the drawing and labels of the approved artboard (D3, D5, D6), in a `Viewbox` that only shrinks (D4). Add the Buttons item with its `PathIcon` after Devices in `MainWindow.xaml` (D1), and create the page in `MainWindow.Attach` and `AppServices`. Verify that the build has 0 warnings and all tests pass. Verify with UI Automation on the built app:
  - the Buttons item is in the pane after Devices and opens the page;
  - the drawing's name and the five labels are read in the order of D5;
  - at a window width of 640 the whole map is visible without a horizontal scroll bar.

  Commit 2.1 and 2.2 together as `feat(status-ui): show the button map on a buttons page`.
- [ ] 2.3 Mention the Buttons page in README.md, in Features and where Limitations names the fixed assignment. Commit `docs: mention the buttons page`.

## 3. Check and pull request

- [ ] 3.1 Developer step. Start the built app, open Buttons and compare the page with the canvas, in the light and the dark theme. Make the window as narrow as it goes and check that the whole map is still there. Send back "ok", or what differs.
- [ ] 3.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(status-ui): show the button map on a buttons page`, and verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive buttons-page` as the last commit of the pull request, after the developer's go-ahead.
