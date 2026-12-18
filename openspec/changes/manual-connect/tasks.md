## 1. Version and design

- [x] 1.1 Raise `VersionPrefix` in `src/OpenBikeClick.App/OpenBikeClick.App.csproj` to 0.6.1 and the example in `CONTRIBUTING.md` to `0.6.1-dev` (design D6). Verify that `.github/scripts/get-version.ps1` prints 0.6.1 and the build has 0 warnings. Commit `chore(distribution): set version 0.6.1`.
- [x] 1.2 Update the design canvas: the Devices page with the check box "Connect when the app starts" on the saved controller's card and Connect disabled next to "Connected", the same card waiting for a manual connect with Connect enabled, and the Status page waiting for a manual connect (design D3, D4), each in the light and the dark theme. Get the developer's approval and record the approved version in `docs/ui-design/README.md`. Commit `docs(status-ui): record the approved manual connect design`.

## 2. Drawing fix

- [x] 2.1 Take screenshots of the Buttons page in the light and the dark theme with the built app, and check that they show the step at both ends of the + tab. Then grow the body's outline rectangle in `ButtonsPage.xaml` so that its stroke is centred on the body's edge (design D5), take the screenshots again and verify that the outline runs smoothly into the tab, and that the build has 0 warnings and all tests pass. Commit `fix(status-ui): smooth the controller outline at the + tab`.

## 3. Setting

- [x] 3.1 Write the tests first (design D1): `RememberedController` connects on startup by default; `JsonSettingsStore` saves and reads `connectOnStartup` both true and false; a file whose controller has no `connectOnStartup` reads as true, keeping the address, model, name, raw dump and update switches. Verify the new tests fail without the change, then add the field and verify they pass. Commit `feat(settings): remember whether to connect on startup`.

## 4. Waiting for the user

- [x] 4.1 Write the tests first (design D2), with the fake transport and adapter: `StartAsync` with a target and `waitForUser` reports `WaitingForConnect` and does not scan; `ConnectAsync` then reports `Connecting` and connects when the controller advertises; after that a drop reconnects without user action; without a target it still reports `NoController`; with Bluetooth off it reports `Unavailable`, and after Bluetooth comes back `WaitingForConnect` again; suspend and resume before the first connect come back to `WaitingForConnect` with the OBC server listening, and after it reconnect; `SetTargetAsync` with another address connects at once; without `waitForUser` everything behaves as before. Verify the new tests fail without the change, then add the state, the flag and `IBridgeRuntime.ConnectAsync`, and pass `waitForUser` from `AppServices.StartAsync`. Verify the tests pass and the build has 0 warnings. Commit `feat(connection-recovery): wait for the user before the first connect`.

## 5. Status and Devices pages

- [x] 5.1 Write the tests first (design D3, D4): in `WaitingForConnect` the controller card shows the tone Idle, "Not connected", "Zwift Click V2 · right unit", "Press Connect when you are ready to ride." and the action "Connect", and the action calls `ConnectAsync`; "No controller" still runs "Choose controller"; the saved device item shows the check box with its saved value and no other item does; changing it saves the settings at once; the saved item's Connect is enabled only in `WaitingForConnect`; Connect on the saved item keeps its box cleared, while Connect on another item saves that controller ticked. Verify the new tests fail without the change, then implement them in the view models, `StatusPage.xaml` and `DevicesPage.xaml`, and verify they pass. Verify with UI Automation on the built app, with a settings file whose controller has the box cleared: the Status card reads as in D3 and its Connect is enabled; the Devices card has the box cleared and Connect enabled. Commit `feat(status-ui): connect the controller by hand`.
- [x] 5.2 Describe the check box in README.md: in Features, and where the README says that the app reconnects on startup. Commit `docs: describe connecting by hand`.

## 6. Check and pull request

- [ ] 6.1 Developer step. Close OpenBikeClick if it runs, start the built app with your Zwift Click V2, and then:
  1. on Devices, check that the saved controller's card shows "Connect when the app starts" ticked and Connect disabled next to "Connected";
  2. clear it, close the app and start it again: Status shows "Not connected" with Connect, and pressing a button on the controller does not connect it;
  3. press Connect on Status, then a button on the controller: it connects, and Y and B shift in MyWhoosh;
  4. leave the controller idle until it sleeps, then press a button: it reconnects without a click in the app;
  5. tick it again, restart the app and check that it connects by itself as before;
  6. open Buttons and check that the outline runs smoothly into the + tab in your theme.

  Send back "ok", or what differs.
- [ ] 6.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(connection-recovery): connect the controller by hand`, and verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive manual-connect` as the last commit of the pull request, after the developer's go-ahead.
