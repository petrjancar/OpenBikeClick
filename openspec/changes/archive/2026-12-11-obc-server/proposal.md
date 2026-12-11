# Proposal

## Why

Milestone 1 turned Click presses into shift events inside the app, but nothing leaves the app yet. Milestone 2 (docs/poc-spec.md, Milestones) adds the other half of the path: an OpenBikeControl (OBC) server that MyWhoosh can discover and connect to, plus a console test client that stands in for MyWhoosh. The press path from controller to client can then be measured (AC-2 latency, AC-4 reliability) before any UI work starts.

## What Changes

- Add the OBC device role to `OpenBikeClick.Core`:
  - OBC message encoding and decoding as pure functions: button state (`0x01`), device status (`0x02`), haptic feedback (`0x03`, read and ignored), app info (`0x04`). This includes a stream reader for TCP, which has no message framing.
  - A TCP server on all local interfaces, one client at a time: a new client replaces the old one (FR-15, FR-16, FR-19).
  - mDNS advertisement as `_openbikecontrol._tcp.local.` with the TXT records the protocol lists, name "OpenBikeClick", and an id that stays the same across runs (FR-14). Behind an interface, with a thin Windows adapter (`DnsServiceRegister`).
  - App Info parsing per client, with a warning when the client lists buttons but not shift up or shift down (FR-17). Device Status on connect, on every change, and every 30 s (FR-18).
  - Shift forwarding:
    - every press and release of Y or B goes to the connected client as button state `0x01`/`0x02`, pressed then released (FR-1 to FR-3);
    - presses with no client are dropped and logged, not queued (FR-4);
    - the in-app latency is measured for each event (AC-2).
  - An OBC client with press/release pair counting, used by the test client and the integration tests.
- Add `tools/OpenBikeClick.ObcTestClient`, a console app that stands in for MyWhoosh. It:
  - discovers the server through mDNS, or takes a host and port;
  - connects and sends App Info;
  - prints every message with a timestamp, and counts press/release pairs per button, flagging any lost or duplicated ones;
  - reconnects when the connection drops.
- Add a `serve` command to ClickProbe. It connects the right-hand Click V2, runs the OBC server with mDNS, forwards shifts, and prints each event's latency plus a summary (p50, p95, max).
- Give `tests/OpenBikeClick.IntegrationTests` its first tests: Core with a fake controller transport, the real TCP server on loopback and the OBC client. They cover press to message, client replacement, presses dropped while no client is connected, and 100 presses with none lost or duplicated. Remove the project's temporary "ignore exit code 8" setting.
- Update docs/poc-spec.md:
  - deviation D-5: AC-4 counts presses the controller reports, because taps shorter than its ~100 ms report tick are never sent (click-reader, Verified protocol);
  - correct the swift-click licence, which GitHub now shows as GPL-3.0.

Out of scope:
- Automatic reconnection of the controller, the keep-awake reset, and PC sleep/resume handling (`connection-recovery`, later).
- Settings and persistence of the selected controller.
- Haptic feedback, which the POC excludes.
- The WinUI app and MyWhoosh acceptance, which is milestone 4. An optional developer check only looks whether MyWhoosh lists the service.

## Capabilities

### New Capabilities

- `obc-server`: the OpenBikeControl device role over mDNS and TCP. It covers advertising, accepting and replacing the client, message encoding and decoding, App Info handling, Device Status, forwarding shifts from button events to the client with latency measurement, and the development test client that stands in for MyWhoosh.

### Modified Capabilities

None. `button-input` already states AC-4 in terms of the states the controller reports. `controller-connection` is used as it is.

## Impact

- **Code:**
  - new `src/OpenBikeClick.Core/Obc/` (protocol, server, client, mDNS interface and Windows adapter);
  - new `tools/OpenBikeClick.ObcTestClient`;
  - a `serve` command in `tools/OpenBikeClick.ClickProbe`;
  - first tests in `tests/OpenBikeClick.IntegrationTests`.
- **Dependencies:** `Microsoft.Windows.CsWin32` (MIT, build-time source generator) for `DnsServiceRegister` and `DnsServiceBrowse`. It adds no runtime package.
- **Windows:** the first server start triggers a Windows Firewall prompt; allow private networks. CI tests connect by port over loopback. mDNS is checked by the developer, because multicast is unreliable on CI runners (docs/poc-spec.md, Testing strategy).
- **Docs:** docs/poc-spec.md (deviation D-5, the swift-click licence).
