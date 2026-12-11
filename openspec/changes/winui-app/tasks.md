# Tasks

## 1. Projects and build (design D1, D9)

- [x] 1.1 Add `src/OpenBikeClick.App` as a WinUI 3 project.
  - Settings: unpackaged, self-contained, `win-x64`, x64 only.
  - Contents: one empty window titled "OpenBikeClick".
  - Packages: `Microsoft.WindowsAppSDK.WinUI` (Microsoft redistributable terms, deviation D-6) and `Microsoft.Extensions.Hosting` (MIT), versions in `Directory.Packages.props`, each licence named in the commit body.
  - Add the project to `OpenBikeClick.slnx`.

  Verify:
  - `dotnet build -c Release` builds it with 0 warnings, and `dotnet test -c Release` still passes;
  - CI's build-test job passes on the pushed branch;
  - if the build needs `msbuild` or warning suppressions, they are scoped to the App project (design risk).
- [x] 1.2 Add `src/OpenBikeClick.Presentation` (Core, `CommunityToolkit.Mvvm`, MIT) and `tests/OpenBikeClick.Presentation.Tests` (xUnit v3 on the Microsoft Testing Platform, like the other test projects), with one placeholder test. Add both to the solution. Verify `dotnet test -c Release` runs the new test project and the coverage gate script still reads only `OpenBikeClick.Core`.

## 2. Bluetooth plumbing (design D3, D4; spec connection-recovery)

- [x] 2.1 Make scanning shared:
  - the WinRT transport counts start and stop calls, and the watcher stops only when the last caller stops;
  - `FakeTransport` counts the same way;
  - `ControllerScanner` and `ControllerSession` each release only their own scan.

  Add unit tests: a scanner that stops while a session waits for an advertisement leaves the session scanning; stopping twice does not go below zero. Verify the tests pass.
- [x] 2.2 Add `IBluetoothAdapterMonitor` (`Missing`, `Off`, `On`, change event) with a thin WinRT adapter (`BluetoothAdapter.GetDefaultAsync`, `Radio.State`, `Radio.StateChanged`) and a fake for tests. Verify the build has 0 warnings and the fake is used by group 4's tests.

## 3. Settings (design D6; spec settings)

- [x] 3.1 Add `ISettingsStore` and `JsonSettingsStore`, which:
  - saves to `%LocalAppData%\OpenBikeClick\settings.json` (folder created on save);
  - writes a temp file and then moves it over the old one;
  - falls back to defaults on a missing, empty or invalid file, or an unsupported controller, with a warning;
  - ignores unknown fields.

  Add unit tests in a temp folder for:
  - a round trip;
  - each fallback case;
  - an unknown field;
  - a temp file left over from an interrupted save, where the previous settings are read.

  Verify the tests pass.

## 4. Controller supervisor (design D2; specs connection-recovery, controller-connection)

- [x] 4.1 Add `ControllerSupervisor` and `ControllerLinkState` as in design D2:
  - target set and cleared;
  - the endless wait for an advertisement;
  - back-off 2/5/10/30 s after `ConnectFailed`, and `Retry()`;
  - reconnect at once after a drop, with `Asleep` after a drop from `Ready`, and "Controller woke up" when it advertises again;
  - fast link on and no idle reset;
  - adapter `Missing`/`Off` → `Unavailable` and the session closed, `On` → loop restarts.

  Add unit tests with `FakeTransport`, the fake adapter monitor and `FakeTimeProvider`, one for each scenario of connection-recovery's controller requirements and each row of the D2 table. Verify the tests pass.
- [x] 4.2 Add a test that a press arriving before the drop is delivered once, and no press is invented on reconnect (the waking press is not replayed). Remove the "does not reconnect" wording from any Core doc comment that states it. Verify the tests pass.

## 5. Runtime and resume (design D5; spec connection-recovery)

- [x] 5.1 Add `IPowerEvents` (Suspending, Resumed) and `BridgeRuntime`:
  - start and stop;
  - an OBC server factory, with a new listener and advertiser per start;
  - `ShiftForwarder` wiring;
  - the server started without waiting for the controller;
  - suspend closes both links, resume rebuilds them;
  - a second resume while rebuilding is ignored;
  - the 2-minute firewall-hint timer, cancelled by a client connecting;
  - one event stream for the UI and the log.

  Add unit tests with fakes and `FakeTimeProvider` for each runtime scenario of the connection-recovery spec and the firewall hint. Verify the tests pass.
- [x] 5.2 Add integration tests, using the runtime with the fake transport, the real TCP server and the loopback test client:
  - a controller drop and reconnect while the client stays connected, with shifts flowing again;
  - suspend and resume with the client reconnecting to the new server;
  - presses with no client are dropped, with no burst after the client connects (test scenario 5);
  - the client connects before and after the controller (test scenario 10).

  Verify the tests pass and the Core coverage gate passes locally.

## 6. Logging (design D7; specs app-logging, controller-connection)

- [x] 6.1 Add `ActivityEntry` and `ActivityLog`. They turn runtime events into entries (time, kind, event, details, latency) for:
  - connection states, adapter changes, client connect and disconnect with reason, App Info;
  - presses sent with latency, and presses dropped with "Dropped: MyWhoosh not connected";
  - warnings and errors;
  - raw dump lines (only while the switch is on) and OBC hex as debug entries.

  Each entry goes to an `ILogger` and to sinks. Add unit tests for the event, details and latency text of each event kind, against the wording in `docs/ui-design/README.md`, and for raw dump switching on and off at run time. Verify the tests pass.
- [x] 6.2 Add `RollingFileLoggerProvider`:
  - one file a day, `openbikeclick-yyyyMMdd.log`;
  - a background writer through a channel;
  - files older than 7 days deleted at start and at day change;
  - debug entries included.

  Add unit tests in a temp folder with `FakeTimeProvider` for the day change, retention (8-day-old file deleted, 3-day-old kept), and the writer not blocking the caller. Verify the tests pass.

## 7. View models (design D8; spec status-ui)

- [x] 7.1 Add `IUiDispatcher` and the bounded activity list (500 newest entries, newest first) to Presentation. Add `StatusViewModel` with:
  - the Controller card text for every `ControllerLinkState`, with battery and address;
  - the MyWhoosh card: waiting or connected, App ID and version, advertised name and actual port;
  - message bars in order (errors, then warnings, then the firewall hint), each with the approved wording and actions (Open Bluetooth settings, Try again, Choose controller).

  Add tests with a fake runtime for every scenario of the status-ui requirements "Controller card", "MyWhoosh card", "Live log on the Status page", "Error and warning messages" and "Firewall hint", and for the bounded list. Verify the tests pass.
- [x] 7.2 Add `DevicesViewModel` and `SettingsViewModel`.
  - `DevicesViewModel`: a 30 s Scan, the list of supported controllers only, the Saved mark, Connect (saves and retargets) and Forget (clears and stops).
  - `SettingsViewModel`: the raw dump switch (saved at once and applied live), the log folder path and the version.

  Add tests for every scenario of the status-ui requirements "Device list" and "Settings page", and of the settings spec's "Remembered controller" and "Raw dump switch". Verify the tests pass.

## 8. WinUI app (design D9; spec status-ui)

- [x] 8.1 Build the shell:
  - custom `Main` with `AppInstance` single instance and redirected activation that brings the first window to the front;
  - the host with the rolling file logger, the settings store, the WinRT transport and adapter monitor, a power adapter on `PowerManager.SystemSuspendStatusChanged`, the runtime and the view models;
  - the runtime starts on launch; closing the window stops it and exits the process.

  Verify `dotnet build -c Release` has 0 warnings. Then launch the built exe twice: the second process exits and the first stays.
- [x] 8.2 Build the window and pages from the approved design (`docs/ui-design/README.md`, layout A), with stock controls only:
  - a `NavigationView` with Status, Devices and Settings, and a Mica backdrop;
  - default size 1100 × 720 (changed from 960 × 640 at the developer's request, see design D9), minimum width 640, with the compact pane and stacked cards below 960;
  - the Status page: cards, InfoBars and log table;
  - the Devices page: Scan, list, hint;
  - the Settings page: switch, log folder, About.

  Verify:
  - the app starts on a PC with the controller off and shows S2 or S7 and the MyWhoosh "Waiting" card;
  - the log folder gets today's file.
- [x] 8.3 Update `README.md`: how to build and run the app with `dotnet run --project src/OpenBikeClick.App -c Release`, and where settings and logs live. Run `dotnet publish src/OpenBikeClick.App -c Release` and start the published exe on this PC. Verify the commands run as written and the published app starts.

- [x] 8.4 Add the app icon the developer chose during 9.4 (concept C, "Click and signal", on the design's App icon page): `tools/make-app-icon.cs` draws `src/OpenBikeClick.App/Assets/AppIcon.svg` and `AppIcon.ico` (16–256 px); the exe, the taskbar and the title bar use it. Verify the built exe carries the icon and the title bar shows it.

## 9. Hardware checks (developer steps; specs connection-recovery, status-ui)

- [x] 9.1 Developer step, first run and device list (test scenarios 1–3, AC-7).
  1. Delete `%LocalAppData%\OpenBikeClick\settings.json` if it exists.
  2. Start the app with the left and right Click V2 both on. Open Devices and Scan: only the right unit is listed.
  3. Connect it, start ObcTestClient, and press Y, B, A, Z and +: only Y and B reach the client.
  4. Close the app, start it again, and press a button on the controller: it reconnects with no click.

  Send back the test client output and the day's log file.
- [x] 9.2 Developer step, controller sleep (test scenarios 4 and 6, AC-5).
  1. With the app and ObcTestClient connected, hold Y for 3 s: exactly one shift.
  2. Leave the controller idle until the card shows "Asleep".
  3. Press B once, wait until the card shows "Connected", and press B again.

  Send back the log file. AC-5 passes if the time from the "Controller found" row ("Woken by a button press") to the next "Controller connected" row is 5 s or less and the second B reaches the client.
- [x] 9.3 Developer step, Windows and Bluetooth events (test scenarios 7, 8, 9, 11, AC-6).
  1. Put the PC to sleep with everything connected, wake it, and press a button.
  2. Restart ObcTestClient during a session.
  3. Turn Bluetooth off in Windows Settings, wait for "Bluetooth is off", then turn it on.
  4. Start the app a second time.

  Send back the log file and a note per step on what the window showed. AC-6 passes if both links are back within 5 s of resume, once the controller advertises.
- [x] 9.4 Developer step, visual check against the approved design.
  1. In light and dark theme, look at the Status page in the states you saw in 9.1–9.3, the Devices page and the Settings page, at the default size and at 640 wide.
  2. List any difference from the frames in `docs/ui-design/README.md`. Each difference is fixed or approved by you.

  Send back the list, or "no differences".
- [x] 9.5 Developer step, MyWhoosh (AC-1, AC-3, test scenarios 10 and 12).
  1. Start MyWhoosh after the app, and accept OpenBikeClick in MyWhoosh's controller settings; note the exact steps.
  2. Then restart in the other order (MyWhoosh first).
  3. Ride with virtual shifting on (not ERG) and shift with Y and B.
  4. Compare the shift response with MyWhoosh's own keyboard shortcut.

  Send back the log file (it holds MyWhoosh's App Info), the acceptance steps, and whether shifting felt as fast as the keyboard.

## 10. Record and close (specs all)

- [x] 10.1 Add a "Verified" section to this change's `design.md`:
  - results of 9.1–9.5 per acceptance criterion AC-1 to AC-7 and per test scenario 1–12;
  - MyWhoosh's App Info and its acceptance steps;
  - AC-2 measured as p95 over 100 presses from the app log.

  Fix any bug found by hand with a regression test first. Verify `openspec validate winui-app --strict` passes.
- [x] 10.2 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.
  Done on 11 December 2026 for the last commit only, at the developer's request: 481 tests passed, Core line coverage 93.91 %. The per-commit run had passed the first 15 commits when it was stopped. An earlier run found a flaky settings save; its fix is folded into `feat(settings): add the json settings store`.
- [ ] 10.3 Push the branch `feat/winui-app` and open the PR titled `feat: add the winui app`. Verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive winui-app` as the last commit of the PR (`docs(openspec): archive winui-app`), before it is merged.
- Developer step: merge the PR on GitHub with a merge commit, after the archive commit is in.
- Next change: `release` (FR-26–28), with the tag-triggered CI build, the exe installer and the GitHub Release.
