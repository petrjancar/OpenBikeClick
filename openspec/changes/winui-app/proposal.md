# Proposal

## Why

Milestones 1–3 proved each piece on its own:
- the Click V2 reader;
- the OBC server, with AC-2 and AC-4 met through ClickProbe;
- the approved window design.

A rider still cannot use OpenBikeClick: there is no app to start. Nothing reconnects the controller after it sleeps, nothing remembers the chosen controller, and nothing recovers after the PC resumes. Milestone 4 builds the WinUI 3 app on the existing Core and closes the POC against real MyWhoosh (AC-1 to AC-7).

## What Changes

- **New WinUI 3 app**, `src/OpenBikeClick.App`: unpackaged, self-contained, x64. One window following the approved design (`docs/ui-design/README.md`, layout A):
  - a Status page with Controller and MyWhoosh cards and a live log;
  - a Devices page with scan, connect and forget;
  - a Settings page;
  - InfoBars for every error and warning in the spec's error table.

  Closing the window exits the app. A second launch activates the first window (FR-21, FR-22).
- **New presentation library**, `src/OpenBikeClick.Presentation`, with no WinUI reference. It holds the view models (CommunityToolkit.Mvvm) and the app's coordinator, so both can be unit-tested. The WinUI project stays thin: XAML and adapters only.
- **Automatic recovery in Core**, a supervisor around the existing `ControllerSession`:
  - It reconnects when the controller drops the link or sleeps, always with the fast link, within 5 s of the controller waking (FR-10, AC-5).
  - It reconnects to the remembered controller on startup (FR-9, AC-7).
  - After Windows resumes, it rebuilds both the BLE link and the OBC server and advertisement from scratch (FR-20, AC-6).
  - It reports "No Bluetooth adapter found" and "Bluetooth is off", and recovers when Bluetooth comes back (test scenario 9).

  The controller is left to sleep. The press that wakes it is lost and logged, as M1 measured and as the approved S3 frame shows. There is no keep-awake reset.
- **Settings in Core:** `%LocalAppData%\OpenBikeClick\settings.json` holds the remembered controller (address, model, name) and the raw BLE dump switch (FR-25). A missing or unreadable file falls back to defaults.
- **Logging:** one log that feeds both the window and a rolling file, `%LocalAppData%\OpenBikeClick\logs\`, rolled daily, kept 7 days. It records:
  - connection changes, client connects and disconnects, App Info, and button events with latency;
  - with the raw dump switch on, every BLE notification as hex;
  - OBC traffic as hex at debug level.
- **Firewall hint:** shown when no OBC client has connected within 2 minutes of advertising.
- **Developer steps:** run the hardware scenarios (controller sleep, PC sleep and resume, Bluetooth off and on, second instance). Accept the controller in MyWhoosh and ride (AC-1, AC-3, test scenario 12).
- **Not in this change:** the release pipeline and installer (FR-26–28). They become a follow-up change. A self-contained `dotnet publish` of the app is checked here.

## Capabilities

### New Capabilities
- `connection-recovery`: keeps the controller link and the OBC server alive without user action. It covers reconnection after a drop or sleep, reconnecting to the remembered controller on startup, a full restart after PC resume, and Bluetooth adapter missing, off and back on.
- `settings`: the JSON settings file, which values it holds, and behaviour when it is missing or corrupt.
- `app-logging`: what is logged and where (rolling file and in-window log), retention, latency per button event, raw dump and OBC hex.
- `status-ui`: the window, Status page, Devices page, Settings page, error and warning messages, the firewall hint, and single instance, as the approved design shows them.

### Modified Capabilities
- `controller-connection`: two changes.
  - "Disconnect reporting" drops "This change does not reconnect automatically"; reconnection now lives in `connection-recovery`.
  - "Raw BLE dump" writes to the app's log file as well as to the probe's console and capture file.

## Impact

- **New projects:**
  - `src/OpenBikeClick.App` (WinUI 3, Windows App SDK);
  - `src/OpenBikeClick.Presentation` (view models);
  - `tests/OpenBikeClick.Presentation.Tests`.

  All are added to `OpenBikeClick.slnx`. CI builds and tests them; the coverage gate stays on `OpenBikeClick.Core`.
- **Core additions:**
  - the controller supervisor;
  - Bluetooth adapter monitoring;
  - power-event, settings-store and log-sink interfaces, each with a thin Windows adapter.
- **New dependencies:** `CommunityToolkit.Mvvm`, `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Hosting` are MIT. The Windows App SDK (WinUI 3) is under the Microsoft Software License Terms, which allow redistributing it with the app. It is allowed as a platform exception: deviation D-6 in `docs/poc-spec.md`, also noted in `AGENTS.md`. The rolling file sink is written in the repo, to avoid another package.
- **Specs:**
  - `openspec/specs/` gains four capabilities;
  - `controller-connection` changes as above;
  - `docs/poc-spec.md` is unchanged.
- **Developer hardware:** the right-hand Click V2, Bluetooth on the PC, MyWhoosh on the same PC, and a trainer for the final ride.
