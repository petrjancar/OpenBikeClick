# Zwift Click → MyWhoosh Bridge — POC Specification

Dec 9, 2026 · Petr

> **Status: completed.** The POC was completed with release v0.4.0 on 12 December 2026. This document is kept as the record of the POC. What the app does now is described in [openspec/specs/](../openspec/specs/), and new work is planned in OpenSpec changes. The [Deviations](#deviations) below, including the licence exceptions D-6 and D-7, still apply.

> This is the Markdown version of the original POC specification (PDF). The text, tables and numbering (FR-n, AC-n, test scenarios) are kept as written. Where the project has since decided differently, the decision is listed under [Deviations](#deviations) and marked in the text with *(see Deviations)*. The Deviations section takes precedence.

## Deviations

Decisions made after the specification was written. They replace the corresponding parts of the text below.

| # | Section | Original text | Decision |
|---|---|---|---|
| D-1 | Testing strategy · Tooling and quality gates | Coverage gate: at least 80 % line coverage of `OpenBikeClick.Core`, and 100 % of the protocol encode/decode code. | Coverage thresholds are enforced per assembly only. The 100 % gate for protocol code is dropped; the only gate is at least 80 % line coverage of the `OpenBikeClick.Core` assembly. |
| D-2 | Development workflow (OpenSpec), step 2 | Seed `openspec/specs/` from this document. | `openspec/specs/` is not seeded up front. Specs grow through the milestone changes: each change adds the requirements for the capabilities it builds, and archiving the change merges them into `openspec/specs/`. This document stays the reference for requirements. |
| D-3 | Suggested solution layout | `OpenBikeClick.sln` | `OpenBikeClick.slnx`, the default solution format of the .NET 10 SDK. |
| D-4 | Development workflow (OpenSpec) | (not covered) | Repository setup (solution skeleton, CI, branch protection, agent instructions) is its own change, `bootstrap-repo`, before milestone 1. It adds no spec requirements. |
| D-6 | Principles · MIT licence | Every dependency and any third-party code must be MIT-compatible (MIT, BSD, Apache-2.0). | The Microsoft platform SDKs that the technical stack requires are allowed under their own redistributable licence terms: the Windows SDK projections and the Windows App SDK (WinUI 3) with the Microsoft packages it pulls in, such as WebView2. They are not MIT, but they may be redistributed with the app. All other dependencies stay MIT, BSD or Apache-2.0, and the project's own code stays MIT. Decided on 11 December 2026 in milestone 4 (`winui-app`). |
| D-7 | Principles · MIT licence; FR-27 | Every dependency and any third-party code must be MIT-compatible. The installer tool (for example Inno Setup or WiX) is the implementer's choice. | The installer is made with Inno Setup, under its own permissive licence (similar to zlib). Its setup program is part of every installer. The exception covers Inno Setup as a build tool only: no code in `src/` uses it. Decided on 11 December 2026 in the `release` change. |
| D-5 | Acceptance criteria · AC-4 | 100 rapid presses, 0 lost, 0 duplicated. | AC-4 counts the presses the controller reports: 100 reported presses, 0 lost, 0 duplicated between the controller's report and the test client. The Click V2 reports button state on its own tick of about 100 ms, so a tap shorter than that is never sent and cannot be counted (milestone 1, `click-reader` design, "Known limit for AC-4"). |

## Purpose and context

Build OpenBikeClick, a Windows 11 desktop app (C#, WinUI 3), that reads a Zwift Click controller over Bluetooth LE and sends gear-shift commands to MyWhoosh using the OpenBikeControl (OBC) protocol. The POC proves the full path from button press to a gear change in MyWhoosh. Everything else, such as button mapping and app-specific actions, comes later.

Two existing projects solve a similar problem and serve as reference points:

- **Swift Click** (Python, Windows only) reads the right-hand Zwift Click V2 over BLE and talks to MyWhoosh over the local network via OBC. Its engine is closed source; only the UI sources are public, under GPL-3.0.
- **BikeControl** (Flutter/Dart, multi-platform) supports many controllers and trainer apps through several connection methods. It is source-available under a non-commercial licence; trainer emulation lives in a private package.

This POC follows the Swift Click architecture: the trainer stays connected directly to MyWhoosh, and the app only adds the controller. If the app crashes, the ride continues; only the shift buttons stop working.

The app is open source under the MIT licence. It is published as source and as an exe installer on GitHub Releases, not through the Microsoft Store.

## Principles

- **MIT licence.** The whole program (source, tests, documentation) is released under the MIT licence, with a `LICENSE` file at the repo root. Every dependency and any third-party code must be MIT-compatible (MIT, BSD, Apache-2.0). No GPL, non-commercial or unlicensed code may be copied in.
- **One purpose.** The app does one thing: turn Zwift Click presses into shift commands for MyWhoosh. Features that do not serve that purpose are rejected.
- **Stability, robustness and reliability first.** Every failure (lost BLE link, controller sleep, PC sleep, MyWhoosh restart, Bluetooth off) is expected and recovered automatically. A press is delivered exactly once or dropped with a log entry, never duplicated. Prefer simple, proven mechanisms over clever ones.
- **Simplicity.** A small codebase, few dependencies, nothing the user has to configure correctly. Defaults work out of the box.
- **User-friendliness.** First run takes three steps: start the app, pick the controller, accept it in MyWhoosh. Every state and error is shown in plain words with the next step to take.
- **Testability.** Testability is a design constraint from the first line of code, with automated tests and measured coverage (see [Testing strategy](#testing-strategy)).
- **Spec-driven development.** Work is planned, implemented and tracked with OpenSpec (see [Development workflow](#development-workflow-openspec)).

## Scope

### In scope

- Zwift Click V2, right-hand controller only.
- One connected controller at a time.
- Shift up and shift down on a single press, with a fixed button assignment.
- Device discovery and selection in the UI; the selected device is remembered and reconnected automatically.
- Connection to MyWhoosh via OpenBikeControl (mDNS + TCP).
- Automatic reconnection of both links after the controller sleeps and after Windows resumes from sleep.
- A WinUI 3 window with a status screen for debugging.
- A standalone test client that stands in for MyWhoosh during development.

### Out of scope

- Click V1, left-hand Click V2, Zwift Play, Zwift Ride and other controllers. Click V1 is no longer sold and cannot be tested.
- Configurable button mapping, double press, long press and hold gestures.
- MyWhoosh-specific actions: junction choice, ERG intensity, menu navigation.
- Screen recognition, simulated mouse clicks or keyboard input.
- Media controls.
- Haptic feedback and LEDs on Click V2.
- Tray icon, autostart, MSIX packaging, code signing, automatic updates, localisation (English UI only), first-run guide or onboarding instructions.
- Trainer connection or trainer emulation of any kind.

## Architecture overview

The app sits between the controller and MyWhoosh; the trainer link stays direct.

```mermaid
flowchart LR
    click["<b>Zwift Click</b><br/>V2, right unit<br/>Y up, B down"]
    subgraph app["OpenBikeClick app (Windows 11)"]
        ble["<b>BLE controller</b><br/>discover, handshake<br/>decode, reconnect"]
        obc["<b>OBC server</b><br/>mDNS advertisement<br/>TCP, shift 0x01/0x02"]
        ui["<b>Status UI and settings</b><br/>WinUI 3 window, JSON settings, rolling log"]
    end
    mywhoosh["<b>MyWhoosh</b><br/>OBC TCP client<br/>virtual shifting"]
    trainer["<b>Smart trainer</b><br/>paired in MyWhoosh"]

    click -- BLE --> ble
    ble --> obc
    obc -- TCP --> mywhoosh
    ble --> ui
    obc --> ui
    mywhoosh <-- "direct link, unchanged" --> trainer
```

During development, the OBC test client stands in for MyWhoosh.

A press travels Click → BLE controller → OBC server → MyWhoosh. The trainer stays paired directly in MyWhoosh, so the app is never in the power or ERG path.

## Functional requirements

### Button assignment (fixed)

| Device | Shift up | Shift down | Other buttons |
|---|---|---|---|
| Click V2, right unit | Y | B | A, Z, + ignored |
| Click V2, left unit | not supported | not supported | not offered in the device list |
| Click V1 | not supported | not supported | not offered in the device list |

### Button behaviour

- **FR-1** A shift fires on button press (down edge), not on release.
- **FR-2** Holding a button does nothing beyond the single shift; no auto-repeat.
- **FR-3** Each press sends an OBC button-state message with the button pressed (`0x01`), followed by a message with it released (`0x00`) when the physical button is released.
- **FR-4** Presses received while MyWhoosh is not connected are dropped, not queued.
- **FR-5** Rapid presses must not be lost or duplicated. Do not debounce away legitimate fast presses.

### Controller connection (Bluetooth LE)

- **FR-6** Discover controllers with `BluetoothLEAdvertisementWatcher`. Do not require Windows pairing.
- **FR-7** Show discovered right-hand Click V2 units in a list; the user picks one. Identify the model and side from advertisement data (to be verified in milestone 1).
- **FR-8** Support exactly one connected controller at a time. Selecting another device disconnects the current one.
- **FR-9** Persist the selected device (Bluetooth address, model, display name). On startup, reconnect to it automatically.
- **FR-10** When the controller sleeps or goes out of range, keep trying to reconnect without user action. When it wakes, the link must recover within 5 s.
- **FR-11** Investigate whether the controller can be kept awake while connected (keep-alive writes or similar). If not possible, automatic reconnection (FR-10) is the fallback.
- **FR-12** Read battery level from the controller (standard BLE Battery Service, if exposed) and show it in the UI.
- **FR-13** The controller can only hold one central connection. The user must not pair it directly in MyWhoosh, Zwift or Zwift Companion; the UI should hint at this when connection fails.

### MyWhoosh connection (OpenBikeControl)

- **FR-14** Run an OBC TCP server and advertise it via mDNS as `_openbikecontrol._tcp.local.` with the required TXT records; the TXT name is "OpenBikeClick" and the TXT id is stable across runs. The port strategy (fixed or dynamic) is the implementer's choice; the advertisement always carries the actual port.
- **FR-15** MyWhoosh and the app always run on the same PC. Still advertise and listen on the local network interface, not only on loopback, because MyWhoosh discovers controllers through mDNS.
- **FR-16** Accept one client at a time. A new client connection replaces the old one (covers a MyWhoosh restart).
- **FR-17** Parse the App Info message (`0x04`) from the client. If it lists supported buttons and Shift Up (`0x01`) or Shift Down (`0x02`) is missing, show a warning.
- **FR-18** Send Device Status (`0x02`) with battery level and connection state every 30–60 s and on every change.
- **FR-19** Keep the server running across client disconnects; the client is expected to reconnect.

### System events

- **FR-20** After Windows resumes from sleep, re-establish both the BLE link and the OBC server/advertisement from scratch.
- **FR-21** Allow only a single running instance. A second launch activates the existing window and exits.

### UI and settings

- **FR-22** One WinUI 3 window, native Fluent design (Mica backdrop, standard controls). Closing the window exits the app. The layout follows the UI design approved in milestone 3. UI language: English only.
- **FR-23** Status screen showing: controller state (scanning / connecting / connected / disconnected), device name and model, battery; MyWhoosh state (advertising / client connected), client App ID and version; a live log of button events with timestamps and per-event processing latency.
- **FR-24** Device list with scan / connect / forget actions.
- **FR-25** Settings stored as JSON in `%LocalAppData%\OpenBikeClick\settings.json`. Do not use `ApplicationData.Current`; it needs package identity, which an unpackaged app does not have.

### Release and distribution

- **FR-26** Pushing a version tag (`vX.Y.Z`) makes CI build a self-contained win-x64 release, package it as an exe installer and publish it as a GitHub Release.
- **FR-27** The installer installs per user without admin rights, adds a Start menu shortcut and registers an uninstaller. The installer tool (for example Inno Setup or WiX) is the implementer's choice.
- **FR-28** No automatic updates in the POC; a new version is installed by running the new installer.

## OpenBikeControl protocol summary

The app plays the **device** role: it advertises a service and runs a TCP server, and MyWhoosh connects to it as a client. The authoritative spec is in the [openbikecontrol-protocol](https://github.com/OpenBikeControl/openbikecontrol-protocol) repo (MIT licence): read `PROTOCOL.md` and `MDNS.md` before implementing, as this summary may lag behind it.

### Discovery and transport

- mDNS service type: `_openbikecontrol._tcp.local.`
- The device listens on a configured TCP port; the spec defines no default (its example uses 8080).
- TXT records: `version=1`, `id`, `name`, `service-uuids` (comma-separated), `manufacturer`, `model`. Keep `id` stable across runs.
- The trainer app discovers the service via Bonjour/Zeroconf and connects as a TCP client.

### Messages

All messages are binary and start with a type byte. The same format is used over BLE and mDNS/TCP.

| Type | Direction | Layout |
|---|---|---|
| `0x01` Button state | device → app | `0x01`, then pairs of `[button ID, value]`; value `0x00` released, `0x01` pressed |
| `0x02` Device status | device → app (mDNS only) | `[0x02, battery 0–100 or 0xFF, connected 0x00/0x01]`; send every 30–60 s and on change |
| `0x03` Haptic feedback | app → device | not used in this POC |
| `0x04` App info | app → device | `0x04`, format version `0x01`, App ID length + string, app version length + string, button count + button IDs; count 0 = all buttons supported |

Example for this POC: shift up pressed = `[0x01, 0x01, 0x01]`, then released = `[0x01, 0x01, 0x00]`. Shift down uses button ID `0x02`.

The spec defines no separate keep-alive message beyond Device Status. Apps are expected to reconnect automatically if the connection drops. The App Info message is cleared when the connection closes.

### Button IDs relevant now and later

- POC: `0x01` Shift Up, `0x02` Shift Down.
- Later: `0x10`–`0x17` navigation (Up, Down, Left, Right, Select, Back, Menu, Home), `0x18` / `0x19` Steer Left/Right, `0x30` / `0x31` Increase/Decrease Difficulty, `0x3B` Change route. Whether MyWhoosh accepts these can be read from its App Info message.

## Technical stack and Windows notes

| Concern | Choice |
|---|---|
| Language / runtime | C#, .NET 10 (LTS) |
| UI | WinUI 3 (latest stable Windows App SDK), Fluent design, Mica backdrop, English only |
| Packaging | Unpackaged, self-contained exe: `WindowsPackageType=None`, `WindowsAppSDKSelfContained=true` |
| Target OS | Windows 11 x64 with a Bluetooth LE adapter |
| BLE | `Windows.Devices.Bluetooth`, `Windows.Devices.Bluetooth.Advertisement`, `Windows.Devices.Bluetooth.GenericAttributeProfile` |
| Crypto (if the Click handshake needs it) | `System.Security.Cryptography.ECDiffieHellman`, `AesGcm` |
| Protobuf (Click payloads) | `Google.Protobuf` |
| TCP server | `System.Net.Sockets.TcpListener` / `Socket` |
| mDNS advertising | Win32 `DnsServiceRegister` via CsWin32, or a managed library such as `Makaretu.Dns.Multicast` |
| Win32 interop | `Microsoft.Windows.CsWin32` |
| Logging | `Microsoft.Extensions.Logging` with a rolling file sink |
| Hosting / DI | `Microsoft.Extensions.Hosting` |

### Implementation notes

- **Separate core from UI.** Put BLE, protocol decoding and the OBC server in a class library with no UI dependency. The WinUI app and the console tools both reference it.
- **Threading.** BLE notifications arrive on background threads. Marshal to the UI with `DispatcherQueue`. Keep the hot path (notification → TCP send) off the UI thread.
- **No manifest capabilities needed.** An unpackaged desktop app runs with full trust, so BLE works without declaring the `bluetooth` capability.
- **Firewall.** The first `TcpListener.Start()` triggers a Windows Firewall prompt. Allow private networks. Report a blocked port in the UI.
- **SmartScreen.** The exe is unsigned; Windows shows a warning on first run. Acceptable for personal use.
- **Sleep and resume.** Subscribe to power-mode changes (`Microsoft.Win32.SystemEvents.PowerModeChanged` or `PowerManager`). On resume, dispose the old `BluetoothLEDevice` and GATT objects and reconnect from scratch.
- **BLE connection loss.** Watch `BluetoothLEDevice.ConnectionStatusChanged`. On disconnect, restart the advertisement watcher and reconnect when the device advertises again.
- **Single instance.** Use `AppInstance.FindOrRegisterForKey` from the Windows App SDK, or a named mutex.

## Error states, logging and diagnostics

Every error state below is shown on the status screen in plain words, with a suggested fix where one exists.

| Error state | Detection | Shown to user |
|---|---|---|
| No Bluetooth adapter | `BluetoothAdapter.GetDefaultAsync()` returns null | "No Bluetooth adapter found" |
| Bluetooth turned off | Adapter radio state is Off | "Bluetooth is off" with a link to Windows settings |
| Controller connect fails | GATT connect or service discovery fails | "Could not connect; make sure the controller is not paired in another app" |
| Handshake fails | No valid response from the controller | "Controller handshake failed" plus raw bytes in the log |
| Port in use | `SocketException` on `TcpListener.Start()` | "Port X is in use" |
| Firewall blocking | No client within N minutes while advertising | Hint to check Windows Firewall for private networks |
| App Info lacks shift buttons | Parsed App Info lists buttons without `0x01`/`0x02` | "MyWhoosh did not report shift support" |
| Second instance | Single-instance check | Existing window is activated |

### Logging

- Log to a rolling file in `%LocalAppData%\OpenBikeClick\logs\` and to the in-window log view. Roll daily and delete log files older than 7 days.
- Log every BLE connection state change, OBC client connect/disconnect, App Info content, and every button event with timestamps.
- For each button event, log the latency from BLE notification receipt to TCP send completion (`Stopwatch` ticks).
- Provide a **raw BLE dump** setting that logs every received notification as hex, with characteristic UUID. This is essential for milestone 1 and for future firmware changes.
- Log every OBC message sent and received as hex at debug level.

## Testing strategy

All logic lives in the core library behind interfaces, so it can be tested without Bluetooth hardware, a network or MyWhoosh. Hardware and MyWhoosh are needed only for the final manual checks.

### Design for testability

- Hide hardware and OS behind interfaces: BLE transport (`IControllerTransport`), mDNS advertiser, TCP listener, power events, settings store, and time (`TimeProvider`). Production implementations are thin adapters with no logic.
- Keep protocol code pure: Click message decoding and OBC message encoding/decoding are functions from bytes to values and back.
- Model the controller link and the OBC client link as explicit state machines driven by events. Every transition, including timeouts, is unit-tested with a fake clock.
- Keep the WinUI layer thin with MVVM (`CommunityToolkit.Mvvm`). View models are tested; views are not.

### Test levels

| Level | Covers | Runs |
|---|---|---|
| Unit | Click decoding against real captured bytes, button assignment, press/release edges, hold, OBC encoding, App Info parsing, state machines, settings | Every build |
| Integration | Core with a fake controller transport, the real TCP server and the OBC test client over loopback: press to message, reconnect, client replacement, presses dropped while disconnected, 100-press reliability | Every build |
| Hardware | Real right-hand Click V2 through ClickProbe and the app: latency, controller sleep, PC sleep/resume | Manual, at each milestone sign-off |
| End-to-end | Real MyWhoosh ride (test scenario 12) | Manual, at POC sign-off |

Automated tests connect to the OBC server by port. mDNS discovery is verified manually, because multicast is unreliable on CI runners.

### Tooling and quality gates

- xUnit for tests, coverlet for coverage, ReportGenerator for reports.
- Coverage gate: at least 80 % line coverage of `OpenBikeClick.Core`, and 100 % of the protocol encode/decode code. The WinUI project is excluded. *(see Deviations, D-1)*
- CI: GitHub Actions on `windows-latest` builds the solution, runs unit and integration tests and publishes the coverage report on every push and pull request. A failed test or a missed gate fails the build.
- Raw BLE captures from milestone 1 are stored as test fixtures, so decoding is tested against real device data.
- Every bug found manually gets a regression test that reproduces it before it is fixed.

## Acceptance criteria and test scenarios

The POC is done when all criteria below pass with a right-hand Click V2, and the quality gates in [Testing strategy](#testing-strategy) are met.

### Acceptance criteria

| ID | Criterion | Target | How measured |
|---|---|---|---|
| AC-1 | Shift up/down in MyWhoosh | Y and B on the right-hand Click V2 change gear in MyWhoosh | Manual ride test with virtual shifting enabled |
| AC-2 | In-app processing latency | Under 10 ms from BLE notification to TCP send | Logged per event; check p95 over 100 presses |
| AC-3 | Perceived latency | Not noticeably slower than MyWhoosh's own keyboard shortcut | Side-by-side manual comparison |
| AC-4 | Reliability | 100 rapid presses, 0 lost, 0 duplicated | Test client counts received press/release pairs |
| AC-5 | Controller recovery | Link restored within 5 s of the controller waking | Timestamped log |
| AC-6 | PC resume recovery | BLE and OBC links restored within 5 s after Windows resumes | Timestamped log |
| AC-7 | Persistence | App reconnects to the remembered controller on startup with no user action | Manual |

### Test scenarios

1. Fresh start, scan, select the right-hand Click V2, shift up (Y) and down (B) via the test client.
2. Press A, Z and + on the right-hand Click V2: no shift is sent.
3. Left-hand Click V2 is not offered in the device list.
4. Hold a button for 3 s: exactly one shift.
5. Press buttons with no client connected: nothing queued; after connecting, no burst of shifts.
6. Leave the controller idle until it sleeps, then press a button: link recovers and the next press shifts.
7. Sleep and resume the PC: both links recover.
8. Restart MyWhoosh (or the test client) during a session: new client accepted, shifts work.
9. Turn Bluetooth off and on: error shown, then automatic recovery.
10. Start the app before MyWhoosh, and MyWhoosh before the app: both orders work.
11. Launch a second instance: the first window is activated, no second server.
12. Real ride in MyWhoosh with virtual shifting on (not in ERG mode, where shifting has no effect).

## Implementation plan and risks

Build in four milestones, riskiest first. Do not start the WinUI app until milestones 1 and 2 pass on their own and the developer has approved the UI design from milestone 3.

### Milestones

1. **Click reader (console app).** Scan, connect, perform the handshake the controller needs, decode button events, print them with timestamps. Include the raw BLE dump. Deliverables: a verified protocol description for the right-hand Click V2 (services, characteristics, handshake, encryption yes/no, message layout, button bit/field for each button, how to tell the right-hand unit from the left-hand unit and other Zwift controllers in advertisement data), and an answer to whether the controller can be kept awake.
2. **OBC server and test client (console apps).** Core library with the mDNS advertisement and TCP server; a separate console test client that discovers the service, connects, sends App Info, prints every message and counts press/release pairs. Wire the Click reader into the server so a physical press reaches the test client. Verify AC-2 and AC-4 here.
3. **UI design in Claude Design (approval gate).** Design the WinUI 3 window in Claude Design before any UI code is written. Cover the status screen, device list, every connection state and every error state from this spec, in light and dark theme, following Windows 11 Fluent design. The developer reviews the design and must explicitly approve it. Iterate until approved; record the approved design (link or exported images) in the OpenSpec change for milestone 4.
   Approved on 2026-12-11: [docs/ui-design/README.md](ui-design/README.md).
4. **WinUI 3 app and MyWhoosh.** Starts only after the UI design is approved. Implement the approved design: status screen, device list, settings, single instance, sleep/resume handling, error states. Any deviation from the approved design needs the developer's approval. Final verification against real MyWhoosh (AC-1 to AC-7).

### Developer involvement

The implementing agent cannot operate the hardware or MyWhoosh. It stops and asks the developer at these points, stating exactly what to do and what to send back:

- **Milestone 1:** press every button on the right-hand Click V2 while ClickProbe records the raw dump; let the controller sleep and wake it; send back the captured logs.
- **Milestone 2:** confirm that a physical press reaches the test client; run the 100-press test.
- **Milestone 3:** review and approve the UI design.
- **Milestone 4:** run the hardware test scenarios (controller sleep, PC sleep/resume, Bluetooth off/on), accept the controller in MyWhoosh, and do the final ride.
- **Release:** create or approve the version tag that triggers the release build.

### Development workflow (OpenSpec)

Development follows [OpenSpec](https://github.com/Fission-AI/OpenSpec), a spec-driven workflow in which the developer and the coding agent agree on what to build before code is written.

1. Run `openspec init` in the repo root and commit the generated `openspec/` folder.
2. Seed `openspec/specs/` from this document: one capability spec per area, with requirements taken from the FR list and WHEN/THEN scenarios taken from the acceptance criteria and test scenarios. Suggested capabilities: `controller-connection`, `button-input`, `obc-server`, `connection-recovery`, `status-ui`, `settings`. *(see Deviations, D-2)*
3. Run each milestone, and each later feature, as one change. `/opsx:propose <name>` creates `openspec/changes/<name>/` with `proposal.md`, spec deltas, `design.md` and `tasks.md`. The developer reviews it before implementation.
4. `/opsx:apply` implements the tasks. Tests are tasks of the same change, not a follow-up.
5. `/opsx:archive` merges the spec deltas into `openspec/specs/`. Archive a change only when its tests pass in CI.

The verified Click protocol from milestone 1 is recorded in that change's `design.md` and in the `button-input` spec. Command spelling differs between AI tools (for example `/opsx-propose` in Cursor and GitHub Copilot).

### Suggested solution layout

*(see Deviations, D-3)*

```
LICENSE                              MIT
README.md
OpenBikeClick.sln
.github/workflows/ci.yml             build, tests, coverage gate (windows-latest)
.github/workflows/release.yml        on version tag: self-contained build, installer, GitHub Release
openspec/specs/                      capability specs (source of truth)
openspec/changes/                    active and archived changes
installer/                           installer definition
src/OpenBikeClick.Core               BLE controllers, Click protocol, OBC server, state machines, settings
src/OpenBikeClick.App                WinUI 3 app (unpackaged, MVVM)
tools/OpenBikeClick.ClickProbe       console: milestone 1 Click reader and raw dump
tools/OpenBikeClick.ObcTestClient    console: stands in for MyWhoosh
tests/OpenBikeClick.Core.Tests       unit tests
tests/OpenBikeClick.IntegrationTests core + fake transport + TCP + test client
```

### Risks and open questions

- **Click protocol (highest risk).** Zwift's controller protocol is proprietary and only partly reverse-engineered. Zwift Play uses a "RideOn" handshake, a 64-byte public key exchange and AES-GCM encrypted protobuf messages. It is not yet confirmed whether Click V2 uses the same scheme. Milestone 1 resolves this.
- **Firmware updates.** A Click firmware update may change the protocol. The raw BLE dump makes diagnosis possible.
- **Keep-awake.** The controller may sleep after button inactivity even while connected. Treat fast reconnection as the primary solution.
- **MyWhoosh behaviour.** Confirm that MyWhoosh discovers the service through mDNS on the same PC, which buttons its App Info declares, and the exact steps to accept the controller in its UI.
- **Licences.** The project is MIT-licensed, so it must not contain code from BikeControl (non-commercial licence; older versions GPL-3.0) or from repos without a licence. Use them only to understand the protocol, then write original code. Code from MIT-licensed sources may be reused with attribution.

## References

Use these to understand the protocols. Copy code only where the licence allows it.

| Resource | What it is useful for | Language | Licence |
|---|---|---|---|
| [Fission-AI/OpenSpec](https://github.com/Fission-AI/OpenSpec) | Spec-driven development workflow used for this project (`openspec init`, `/opsx:propose`, `/opsx:apply`, `/opsx:archive`) | Node.js CLI | MIT |
| [OpenBikeControl/openbikecontrol-protocol](https://github.com/OpenBikeControl/openbikecontrol-protocol) | Authoritative OBC spec: `PROTOCOL.md`, `MDNS.md`, `BLE.md`; `examples/` and `implementations/` folders | spec | MIT |
| [OpenBikeControl/bikecontrol](https://github.com/OpenBikeControl/bikecontrol) | Working Click V1/V2 BLE handling and an OBC implementation; best reference for the Click protocol | Dart (Flutter) | Non-commercial licence; versions before tag `gpl3` are GPL-3.0. Read, do not copy. |
| [benoitzelsmann/swift-click](https://github.com/benoitzelsmann/swift-click) | Closest feature match (Click V2 right + MyWhoosh via OBC); README describes behaviour and setup flow in MyWhoosh | Python (UI only public) | GPL-3.0. Read, do not copy. |
| [ajchellew/zwiftplay](https://github.com/ajchellew/zwiftplay) | Reverse-engineering notes for Zwift Play: "RideOn" handshake, key exchange, AES-GCM, protobuf; includes a .NET app and notes on AAD handling differences in .NET | Java / C# | None visible. Read, do not copy. |
| [jat255/zwift_click_handling](https://github.com/jat255/zwift_click_handling) | Small Click (V1) to keypress bridge, built on ajchellew's and Makinolo's findings | Python | MIT (reusable with attribution) |
| [bikecontrol.app](https://bikecontrol.app) blog: MyWhoosh partnership | Confirms MyWhoosh supports controllers via OBC; menu navigation is planned, not yet available | web | n/a |

### Microsoft documentation to consult

- Bluetooth LE in UWP/WinRT: `BluetoothLEAdvertisementWatcher`, `BluetoothLEDevice`, GATT client.
- Windows App SDK: unpackaged deployment, self-contained mode, `AppInstance` single-instancing.
- `DnsServiceRegister` (Win32 DNS-SD API) for mDNS advertising.
