# Design

## Context

See proposal.md for why. The Core library already does each job once, but nothing runs them continuously:

- **`ControllerSession`** makes one connect attempt per `ConnectAsync`. It waits up to 30 s for an advertisement and reports `NotFound` after that, then `Connecting`, `Handshaking`, and `Ready` or `HandshakeFailed`. A drop raises `Disconnected`. The session can be connected again after a drop. Its `FastLink` option requests a 15 ms interval, which M1 measured as about 2 s faster per connect.
- **`ObcServer`** can be started once: the listener is disposed on stop. It reports:
  - `Warning` ("Port X is in use", "MyWhoosh did not report shift support");
  - client connect and disconnect, App Info;
  - `ButtonSent` with latency, `ButtonDropped` with a reason;
  - `Traffic`.
- **`ShiftForwarder`** binds one session to one server.
- **`ControllerScanner`** and `ControllerSession` both start and stop scanning on the same `IControllerTransport`. Today a scanner's `Stop` would stop the scan that a waiting session needs.
- **What M1 measured:**
  - The controller drops the link 61–65 s after its last press.
  - It advertises again only when a button is pressed, and that press is lost.
  - With the fast link, shifting works again about 5 s after the press.
  - One early drop came 117 s after connect.
- **The approved design** (`docs/ui-design/README.md`, layout A) fixes the pages, the cards, the log columns (Time, Event, Details, Latency), the message bars and their wording.
- **Build rules:**
  - Build is `net10.0-windows10.0.26100.0`, warnings as errors, central package versions.
  - CI runs `dotnet build` and `dotnet test` on `windows-latest`.
  - The coverage gate is 80 % of `OpenBikeClick.Core` only.

## Goals / Non-Goals

**Goals:**
- All app behaviour that can be tested without hardware lives in Core or Presentation and is unit-tested with fakes and `FakeTimeProvider`. The WinUI project only holds XAML, bindings and OS adapters.
- New Core code keeps the Core coverage gate.
- One composition root decides object lifetimes. A PC resume rebuilds the controller and server objects instead of resetting them.

**Non-Goals:**
- An installer or release workflow (follow-up change).
- UI automation tests of the WinUI views; views are checked by the developer against the approved design.
- Keeping the controller awake, and any feature not in the approved design.

## Decisions

### D1. Projects

| Project | Holds | References |
|---|---|---|
| `src/OpenBikeClick.Core` | Existing code, plus the runtime pieces below (supervisor, runtime, settings, activity log, rolling file log) | `Microsoft.Extensions.Logging.Abstractions` |
| `src/OpenBikeClick.Presentation` | View models, the activity-entry list, `IUiDispatcher` | Core, `CommunityToolkit.Mvvm` |
| `src/OpenBikeClick.App` | WinUI 3 window, pages, XAML, OS adapters (power, adapter radio, single instance), the composition root | Presentation, Core, `Microsoft.WindowsAppSDK.WinUI`, `Microsoft.Extensions.Hosting` |
| `tests/OpenBikeClick.Presentation.Tests` | View model tests | Presentation |

New Core tests go into `OpenBikeClick.Core.Tests`, and runtime-over-loopback tests into `OpenBikeClick.IntegrationTests`.

Alternative: view models inside the WinUI project. Rejected: tests would need a WinUI test host and the Windows App runtime.

The App project references `Microsoft.WindowsAppSDK.WinUI` (with the Foundation and InteractiveExperiences packages it pulls in), not the `Microsoft.WindowsAppSDK` metapackage. The metapackage also brings the AI, ML, Search and Widgets packages, which the app does not use and which would only grow the self-contained output. The Windows App SDK is under Microsoft's redistributable licence terms, allowed by deviation D-6.

The App project:
- sets `UseWinUI`, `WindowsPackageType=None`, `WindowsAppSDKSelfContained=true`, `SelfContained=true`, `RuntimeIdentifier=win-x64` and `Platforms=x64`;
- is excluded from coverage.

### D2. Controller supervisor

`ControllerSupervisor` in Core owns one `ControllerSession` and one target address.

**Its loop:**
- wait for the adapter to be on;
- call `ConnectAsync(address)`;
- on `NotFound`, call it again at once, with no limit (the 30 s timeout only bounds one wait);
- on `ConnectFailed`, wait 2, 5, 10, then every 30 s, and try again;
- on `Ready` or `HandshakeFailed`, wait for `Disconnected`, then start again at once.

`Retry()` (the "Try again" action) skips the current wait. `SetTarget(address | null)` (connect, forget) cancels the loop and starts a new one. The session is created with `FastLink = true` and no `ResetAfterIdle`.

**What it shows to the UI:**

| `ControllerLinkState` | When | Card |
|---|---|---|
| `NoController` | No target | "No controller" (S7) |
| `Unavailable` | No adapter, or radio off | "Unavailable" (S12, S13) |
| `Connecting` | First wait after start or target change, then connecting or handshaking | "Connecting…" (S2, S4) |
| `Asleep` | Waiting for an advertisement after a drop from `Ready` | "Asleep" (S3) |
| `Ready` | Session `Ready` | "Connected" (S1) |
| `HandshakeFailed` | Session `HandshakeFailed` | warning (S5) |
| `ConnectFailed` | Waiting between attempts after `ConnectFailed` | error with Try again (S6) |

When an advertisement arrives in `Asleep`, the supervisor logs "Controller woke up", which covers the lost waking press (spec "Waking press is not replayed").

Alternative: a reset every 30 s idle to keep the controller awake. Rejected by the developer (proposal); it would also put the controller offline for about 4 s in every 30 s.

### D3. Scanning shared between the device list and the supervisor

The WinRT transport counts start and stop calls. The watcher runs while any caller holds a scan, and stops when the last caller releases it. The fake transport in the tests counts the same way, so tests can check that a device-list scan never stops a waiting reconnect.

Alternative: pause the supervisor while the Devices page scans. Rejected: the controller could wake during the scan and miss AC-5.

### D4. Bluetooth adapter

`IBluetoothAdapterMonitor` in Core reports `Missing`, `Off` and `On`, and changes. The WinRT adapter:
- uses `BluetoothAdapter.GetDefaultAsync()` (null → `Missing`) and the adapter's `Radio.State`;
- watches `Radio.StateChanged`;
- lives in Core next to the WinRT transport, as a thin adapter without logic.

On `Off`, the supervisor cancels its attempt and closes the session. On `On`, it starts its loop again.

### D5. Runtime and resume

`BridgeRuntime` in Core is the one object the app starts and stops. It owns:
- the adapter monitor;
- the supervisor;
- an `ObcServer` built by a factory, with a new listener and advertiser each time;
- the `ShiftForwarder` between them;
- the firewall-hint timer.

It exposes one event stream (`RuntimeEvent` records) for the UI and the log. On `IPowerEvents.Suspending` it stops the supervisor, which closes the session, and stops the server. On `Resumed` it builds a new server and a new forwarder and starts the supervisor again; the session is reused, as every connect starts it afresh (FR-20).

The App's power adapter uses the Windows App SDK `PowerManager.SystemSuspendStatusChanged`.

Alternative: `Microsoft.Win32.SystemEvents.PowerModeChanged`. Rejected: it needs its own message window, and the Windows App SDK API is already a dependency.

**Firewall hint:** a one-shot timer of 2 minutes (`TimeProvider`) that starts when the server starts. A client connecting cancels it and clears the hint. The spec leaves N open; 2 minutes is longer than MyWhoosh's start-up and short enough to help on a first ride.

### D6. Settings

`ISettingsStore` in Core, with `JsonSettingsStore` (System.Text.Json):
- **Shape:** `{ "controller": { "address": "F4:C4:…", "model": "ClickV2", "side": "Right", "name": "…" } | null, "rawDump": false }`.
- **Saving:** write a temp file in the same folder, then `File.Move(overwrite: true)`. A move within one volume replaces the file whole.
- **Reading:** any read or parse error, or a controller that is not a right-hand Click V2, gives defaults and a logged warning.
- **Tests** run against a temp folder.

### D7. Logging

**`ActivityLog`** in Core subscribes to the runtime's events and turns each one into an `ActivityEntry`:
- the time;
- a kind (`Info`, `Shift`, `Dropped`, `Warning`, `Error`, `Debug`);
- Event, Details and Latency text, matching the approved log columns.

It writes each entry to an `ILogger` and to the window's list. Raw dump lines and OBC hex are `Debug` entries: they go to the file only, and raw dump lines only while the switch is on.

A change of the controller link's connection interval during a session is a `Debug` entry ("Link interval changed", in ms). It was added during 9.5, when shifts sometimes felt late and the log could not show whether Windows had slowed the link.

MyWhoosh 5.7.0 sends a single `00` byte every 4 s, which the OBC protocol document does not describe. The server reads it as a keep-alive and ignores it (obc-server delta); before 9.5 each one was logged as an unreadable-message warning.

**`RollingFileLoggerProvider`** in Core (an `ILoggerProvider`):
- one file a day, `openbikeclick-yyyyMMdd.log`;
- a single background writer fed by a channel, so the button hot path never waits on disk;
- deletes files older than 7 days at start-up and at each day change;
- tested with a temp folder and `FakeTimeProvider`.

Alternative: Serilog with its file sink (Apache-2.0). Rejected: three more packages for about 100 lines of code.

**The window list** is a bounded list of the newest 500 entries in Presentation, newest first. It is filled through `IUiDispatcher`, so the BLE and TCP threads never touch UI objects.

### D8. View models

All view models live in Presentation and use CommunityToolkit.Mvvm `ObservableObject` and `RelayCommand`:
- **`StatusViewModel`:** the Controller card, the MyWhoosh card, the message bars and the log.
- **`DevicesViewModel`:** Scan runs a 30 s scan, then stops. The list holds only supported controllers, with the remembered one marked. It offers Connect and Forget.
- **`SettingsViewModel`:** the raw dump switch, the log folder and the version.

Message bars are computed from the runtime state, so each disappears when its cause is gone. Errors come first: adapter, connect failed. Warnings follow: handshake, port, shift support. The firewall hint is info.

The view models map states to the exact strings of the approved wording. Tests compare those strings, so a wording change is a visible test change.

### D9. App shell

The App project:
- **Custom `Main`** (`DISABLE_XAML_GENERATED_MAIN`): calls `AppInstance.FindOrRegisterForKey("OpenBikeClick")` before XAML starts. A second instance redirects its activation and exits; the first brings its window to the front (`SetForegroundWindow` via CsWin32).
- **Host:** `Microsoft.Extensions.Hosting` builds the services: logging with the rolling file provider, the settings store, the WinRT adapters, the runtime and the view models. The runtime starts on launch and stops when the window closes, and the process exits after that.
- **Window:**
  - a `NavigationView` with Status, Devices and Settings, and a Mica backdrop;
  - opens at 1100 × 720. The approved design said 960 × 640, but at that outer size the content is just under the 960 breakpoint and the cards stack; the developer asked for a larger default during 9.2;
  - minimum 640 × 720. At 640 wide the pane is compact and the cards stack (visual states); the minimum height was 480 until the developer found the log cut off below the stacked cards during 9.4;
  - the theme follows Windows;
  - the app icon is concept C, "Click and signal", which the developer chose during 9.4 from three concepts on the design's App icon page. `tools/make-app-icon.cs`, a .NET file-based app using WPF, draws it on a 256 grid and writes `Assets/AppIcon.svg` and `Assets/AppIcon.ico` (16, 20, 24, 32, 40, 48, 64 and 256 px, each drawn at its own size). The exe takes the `.ico` as `ApplicationIcon`, `AppWindow.SetIcon` gives it to the taskbar and Alt+Tab, and the title bar shows the SVG.
- **Controls:** stock only, as approved: InfoBar, ListView, ToggleSwitch, ProgressRing, HyperlinkButton. "Open Bluetooth settings" launches `ms-settings:bluetooth`.
- **Version:** read from the assembly's informational version.

### D10. Tests

| Where | What |
|---|---|
| Core.Tests | Supervisor: every state change, back-off with a fake clock, retry, target change, adapter off/on, drop and wake. Runtime: suspend/resume rebuilds, firewall timer, event stream. Settings: round trip, damaged file, unsupported controller, safe replace. Rolling file: day change, retention. Activity log: entry text for each event, raw dump on and off. Transport scan counting (fake). |
| IntegrationTests | Runtime with the fake transport, the real TCP server and the loopback test client: a drop and reconnect while the client stays connected, a resume while the client reconnects, presses dropped with no client and no burst after it connects (test scenario 5). |
| Presentation.Tests | Each view model against a fake runtime: card text for every link state, message bar order, firewall hint, the device list filter and Saved mark, Forget, the bounded log. |

## Risks / Trade-offs

- [The XAML compiler or Windows App SDK build tasks fail under `dotnet build` on CI, or produce warnings that break warnings-as-errors] → The first task builds an empty window in CI before any other app code. If it fails, CI switches that job to `msbuild`, and generated-code warnings are scoped off in the App project only.
- [`OpenBikeClick.slnx` is not read by some WinUI tooling] → The bootstrap design keeps a `.sln` fallback; use it only if the build fails.
- [The waking press is lost, which can surprise a rider] → The Asleep card says to press a button to wake the controller, and the log names the wake-up (approved S3).
- [The controller drops early (117 s after connect in M1)] → It is handled like any other drop: the supervisor reconnects at once.
- [PC resume events come late or twice] → Resume is idempotent: the runtime rebuilds only from the running state, and a second resume while rebuilding is ignored.
- [The first press after start took 8–12 ms in M2, above AC-2's 10 ms for one message] → AC-2 is measured as the p95 over 100 presses, where it was 1.72 ms. If a field run shows a slow first press anyway, warm the send path at server start (a follow-up, not now).
- [Writing the log to disk slows the hot path] → File writes run on the background writer (D7), and the latency in the log stops at TCP send completion.

## Migration Plan

There is nothing to migrate: this is the first app version. The settings file is created on first save.

ClickProbe and ObcTestClient keep working unchanged. The probe still uses `ControllerSession` directly, and its options (reset, handshake variants) stay for diagnostics.

## Verified

Verified on 11 December 2026 by the developer, with the right-hand Click V2 (firmware 1.2.0) on Windows 11. The app ran with `dotnet run -c Release` on a PC with a wired network connection, with ObcTestClient (9.1–9.3) and with MyWhoosh 5.7.0 (9.5). One MyWhoosh ride ran with the app's published folder on a second laptop on Wi-Fi. Bugs found by hand are named below by their fix. Each fix in Core or Presentation came with a regression test written first; the two window fixes (switch label, minimum height) are XAML and window settings, which no test covers.

| Criterion | Verified |
|---|---|
| AC-1 | In two rides with virtual shifting on, Y and B changed gear in MyWhoosh. The second ride had 118 presses (57 Y, 61 B), 236 messages sent and none dropped. |
| AC-2 | Over the 118 presses of the second ride: p50 0.3 ms, p95 0.6 ms, max 8.7 ms. Over all 236 messages: p95 0.5 ms. The first ride gave p95 0.5 ms over 168 messages. |
| AC-3 | Shifts with the Click felt the same as MyWhoosh's own keyboard shortcut. Both show a delay that is MyWhoosh's: the app sends within 1 ms, the Bluetooth link stayed at 15 ms, and the delay was the same on Wi-Fi and on a cable. |
| AC-4 | Not repeated with the app. It was verified in milestone 2 (108 presses, 0 lost, 0 duplicated, obc-server change) on the same Core path; in this change no press or release was dropped in either ride. |
| AC-5 | The controller dropped the link after 61–62 s without a press. In every wake-up, "Controller found" to "Controller connected" took 1.1–1.6 s (every wake-up in 9.2, 9.3 and both rides), and the next press shifted. |
| AC-6 | After resume, the OBC server advertised again within 0.8 s and the test client reconnected within 6 s (its own retry is every 6 s). The controller sleeps while the PC sleeps; after the developer logged in and pressed a button, it connected in about 4 s. |
| AC-7 | After a restart the app reconnected the saved controller with no click (9.1), on every start since. |

| Scenario | Verified |
|---|---|
| 1 | First start with no settings showed "No controller" and "Waiting for MyWhoosh". Devices → Scan → Connect on the right-hand unit, then Y and B reached the test client. |
| 2 | A, Z and + were logged as "No action"; nothing was sent. |
| 3 | With both units awake, only the right-hand unit was listed. |
| 4 | Holding Y for 3 s gave one press and one release, so one shift. |
| 5 | Not repeated by hand; covered by unit tests (a press with no client is dropped with its reason, nothing is queued) and by milestone 2. |
| 6 | See AC-5. |
| 7 | See AC-6. First run: the controller's setup hung after a link drop at resume, and it never reconnected (fixed: "stop waiting on a hung controller setup"). Retest: each second 30 s scan window was dead, so a wake press could wait 30 s more (fixed: "restart the scan after the watcher stops"). Second retest passed. |
| 8 | Restarting the test client during a session: it was accepted again and received shifts. MyWhoosh reconnected on its own after a restart too. |
| 9 | Bluetooth off showed the red "Bluetooth is off" bar and the "Unavailable" card; 5 s after Bluetooth came back on, the controller was connected again. |
| 10 | Both start orders worked. In either order, MyWhoosh needs the user to search for OpenBikeControl devices on its pairing screen and accept OpenBikeClick (below). |
| 11 | A second launch brought the first window to the front, with no second window or server. |
| 12 | Two rides in MyWhoosh with virtual shifting on (AC-1). |

**MyWhoosh.** App Info: `mywhoosh`, version `5.7.0`, buttons `01 02 03 10 11 12 13 14 15 16 17 18 19 40`. MyWhoosh also sends a single `00` byte every 4 s, which the protocol document does not describe; the server now ignores it as a keep-alive (fix: "ignore the keep-alive byte mywhoosh sends"). Acceptance steps: on MyWhoosh's device pairing screen at start, press the button that searches for OpenBikeControl devices; MyWhoosh finds the OpenBikeClick instance and asks whether to connect; answer yes. This is needed in both start orders.

**Window (9.4).** Status, Devices and Settings were checked in light and dark theme, at the default size and at the minimum size. Fixed during the checks:
- the Connect button that stayed until the link was up, and an empty button on the Controller card ("hide connect and empty card buttons");
- a default size whose cards stacked ("open the window wide enough for two columns");
- the switch label written in the Windows display language ("label the raw dump switch in english");
- a minimum height that cut off the log ("keep the log visible at the minimum window size").
The app icon (concept C) was added at the developer's request.
