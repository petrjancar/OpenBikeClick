# Design

## Context

Milestone 1 left `OpenBikeClick.Core` with a `ControllerSession` that raises `ButtonChanged` with a `ShiftAction` for every press and release of the right-hand Click V2 (design of `click-reader`, archived). Those events are raised synchronously on the Bluetooth notification thread. Hardware and OS sit behind interfaces with thin adapters, time comes from `TimeProvider`, and protocol code is pure (AGENTS.md).

The OpenBikeControl protocol was read from its repository (MIT), on 11 December 2026: `PROTOCOL.md`, `MDNS.md` and `BLE.md`. Facts that shape this design:

- **Messages:** each starts with a type byte.
  - `0x01` button state: `[01][id][value]…` pairs, with no count and no end marker.
  - `0x02` device status: `[02][battery or FF][connected]`, always 3 bytes.
  - `0x03` haptic: 4 bytes, app to device.
  - `0x04` app info: `[04][format 01][len][app id UTF-8][len][version UTF-8][count][ids…]`, each string 0–32 bytes, count 0 meaning all buttons.
- **TCP framing:** none is defined beyond the type byte. Fixed lengths make `0x02` and `0x03` self-delimiting, and length fields do the same for `0x04`. `0x01` is not self-delimiting when several pairs or messages arrive in one read.
- **mDNS:**
  - service `_openbikecontrol._tcp.local.`, instance `<name>._openbikecontrol._tcp.local.`;
  - TXT `version=1`, `id` (example: 12 lowercase hex characters), `name`, `service-uuids` (the OBC BLE service UUID `d273f680-d548-419d-b9d1-fa0472345229` in the example), `manufacturer`, `model`;
  - no port is mandated.
- **Client side:**
  - the app SHOULD send App Info right after connecting, and the device SHOULD assume all buttons when App Info is missing;
  - App Info is cleared when the connection closes;
  - the app reconnects on its own.
- **Device rules:**
  - send `0x01` only on changes, and send every physical press as its own press and release, with no cooldown and no coalescing;
  - send Device Status every 30–60 s;
  - MDNS.md asks devices to support several simultaneous clients, which docs/poc-spec.md FR-16 replaces with one client at a time (D4).
- **Reference trainer app:** its Python example reads one type byte and then whatever bytes are available for `0x01`. A receiver like that only works if each message arrives on its own.

## Goals / Non-Goals

**Goals:**
- A press reaches the client with in-app latency under 10 ms at p95 (AC-2), with every reported press delivered exactly once (AC-4, deviation D-5).
- Every server and client behaviour runs in unit tests with fakes and a fake clock. A loopback integration suite runs the real TCP code.
- Nothing to configure: a stable id, a preferred port with fallback, and mDNS through the OS.

**Non-Goals:**
- Several simultaneous clients, haptic feedback, analog buttons, and button IDs other than `0x01` and `0x02`.
- Re-registering after PC resume (FR-20) and logging to files; both come with the app (milestone 4).
- Controller reconnection behaviour; ClickProbe's existing diagnostic reconnect loop is reused as is.

## Decisions

### D1. One button pair per `0x01` message, written on its own

Every button-state message carries exactly one `[id][value]` pair, so it is always 3 bytes. Each message is one write on a socket with Nagle's algorithm turned off (`NoDelay`), so it normally travels in its own TCP segment. Two buttons changing in one controller message become two messages, release before press, the order the edge detector already emits.

- This makes `0x01` self-delimiting for our own test client, which reads it as exactly 3 bytes.
- It is the best fit for receivers that treat one read as one message, like the reference example.
- Alternative, batching pairs into one message as BLE.md suggests: it saves nothing over TCP, and it breaks any receiver that expects 3 bytes. Rejected.

### D2. Stream readers for both directions

`ObcStreamReader` is a pure incremental parser. It takes bytes as they arrive and returns complete messages; bytes not yet complete wait for the next read. There is one table for each direction.

- **Client to server:**
  - `0x03` is 4 bytes and is ignored;
  - `0x04` ends where its length fields say;
  - a format version other than `0x01`, or an unknown type, cannot be framed, so the reader logs the buffered bytes as hex, discards them, and starts again with the next read.
- **Server to client:** `0x01` is 3 bytes (D1) and `0x02` is 3 bytes; unknown types are handled the same way.

Strings are decoded as UTF-8. Lengths above 32 are accepted leniently, up to the 255 a length byte allows, and logged.

### D3. Server as a single-writer loop

`ObcServer` owns one `Channel` of work items:
- client attached;
- client gone;
- button event;
- controller status changed;
- status tick;
- App Info received.

One loop takes them in order and is the only code that writes to a client. This gives ordering, exactly-once delivery and the press bookkeeping without locks:
- **Button event with no client:** dropped, and reported as `Dropped`.
- **Press:** written, and the button is added to the client's set of pressed buttons.
- **Release:** written only if that set holds the button; otherwise dropped (FR-4, the "client connects while a button is held" case).
- **Write failure:** the client is closed and reported gone.

The Bluetooth thread only does a non-blocking `TryWrite` into the channel, so the hot path is a queue hop and one socket write. Accept and read loops run per listener and per client, and post into the same channel.

Alternative, locks around a shared client reference: it is harder to test for ordering, and it lets a slow write block the Bluetooth thread. Rejected.

### D4. One client; a new one replaces the old one

When the accept loop gets a connection, it posts "client attached". The writer loop then closes the previous client, clears its pressed set and App Info, sends Device Status to the new client, and reports the change (FR-16). This deliberately departs from MDNS.md's "multiple simultaneous connections": with one trainer app on the same PC, a second connection almost always means the first one is dead (a MyWhoosh restart). Keeping it would leave a half-open socket receiving shifts.

### D5. Listener: all interfaces, preferred port with fallback, keep-alive

`TcpObcListener` binds an IPv6 dual-mode socket to `IPv6Any`, which also accepts IPv4 on every interface (FR-15).

- **Port:** it tries the preferred port, 47811 by default, which is outside Windows' dynamic range 49152–65535. On `AddressAlreadyInUse` it binds port 0, and reports the preferred port as in use along with the actual port.
  - A fixed port keeps the address the same across restarts, in case a client caches the resolved address.
  - The fallback means a taken port never stops the app.
- **Accepted sockets:** `NoDelay` is on, and TCP keep-alive is set to 10 s idle, a 2 s interval and 5 probes, so a dead peer is noticed within about 20 s, inside one Device Status interval.

The listener holds no further logic, and the integration tests run it for real, including the port-in-use case.

### D6. mDNS through the Windows DNS service API

`DnsServiceAdvertiser` registers the service with Win32 `DnsServiceRegister` and removes it with `DnsServiceDeRegister`. `DnsServiceBrowser`, used by the test client, uses `DnsServiceBrowse` and `DnsServiceResolve`. Both are generated with `Microsoft.Windows.CsWin32` (MIT, a build-time source generator, so nothing ships at runtime). They sit behind `IServiceAdvertiser` and `IServiceBrowser`, and as logic-free adapters they are excluded from coverage.

- Instance name: "OpenBikeClick". Host: `<computer name>.local`. Addresses are left to the OS responder.
- TXT records:
  - `version=1`;
  - `id`, from D7;
  - `name=OpenBikeClick`;
  - `service-uuids=d273f680-d548-419d-b9d1-fa0472345229`;
  - `manufacturer=OpenBikeClick`;
  - `model=Zwift Click V2`.

The server registers after the listener has its port and deregisters on stop (spec "Server stops").

Alternative, `Makaretu.Dns.Multicast` or a managed responder: it binds UDP 5353 next to Windows' own mDNS responder, and takes a dependency the OS makes unnecessary. Rejected. The poc-spec lists both options.

### D7. Stable id from the machine GUID

The id is the first 6 bytes of SHA-256 over `"OpenBikeClick:" + MachineGuid`, written as 12 lowercase hex characters like the protocol's example. `MachineGuid` is read from `HKLM\SOFTWARE\Microsoft\Cryptography`, and the computer name is the fallback when that value is missing.

- It is the same on every run with no settings file (settings arrive in milestone 4).
- The hash keeps the GUID out of the network, and it is not a Bluetooth or MAC address.
- The derivation is a pure function with tests. The registry read is a one-line adapter.

### D8. Device Status

The server keeps the last known battery level (`0xFF` when unknown) and whether the controller is ready. It sends `02 <battery> <ready>`:
- to a new client;
- when either value changes;
- on a 30 s `TimeProvider` timer, the lower end of the protocol's 30–60 s, so status also probes the connection.

`ShiftForwarder` feeds these values from `ControllerSession` state and battery events.

### D9. Shift forwarding and latency

`ShiftForwarder` connects a `ControllerSession` to an `ObcServer`:
- `ShiftUp` maps to button `0x01` and `ShiftDown` to `0x02`;
- events with `ShiftAction.None` are ignored.

To measure AC-2, `ControllerButtonEvent` gains `ReceivedTimestamp`, the value of `TimeProvider.GetTimestamp()` taken first thing in the notification handler. The writer loop takes `TimeProvider.GetElapsedTime(ReceivedTimestamp)` after the socket write completes, and reports `Sent(button, value, latency)` or `Dropped(button, value, reason)`. The click-reader edge detector and assignment stay as they are.

### D10. OBC client in Core

`ObcClient` is the MyWhoosh stand-in that both the integration tests and the test-client tool use:
- it resolves an endpoint, either a fixed host and port or through `IServiceBrowser`;
- it connects, sends App Info (default app id `obc-test-client`, its version, buttons `01 02`), and reads messages with the server-to-client reader;
- it reports each message with a timestamp;
- after a drop or refusal, it waits 1 s and starts again.

`PressPairCounter` is a pure counter per button. A press while already pressed and a release without a press are counted as anomalies.

Putting the client in Core keeps the tool a thin console and lets the integration tests use the exact same code. Core still holds only protocol and connection code, with no UI.

### D11. Console tools

- **`ObcTestClient`**: `[--host H --port P] [--app-id X] [--app-version V] [--buttons all|01,02,…] [--minutes N]`.
  - Without a host, it browses mDNS for 5 s and connects to the first OpenBikeClick it finds.
  - It prints every message (hex and decoded), connects and disconnects, and on exit, a summary of pairs and anomalies per button.
- **`ClickProbe serve`**: `serve <address> [--port N] [--fast-link] [--dump] [--minutes N]`.
  - It reuses the connect command's identify step and reconnect loop, and starts the server with mDNS and the forwarder.
  - It prints server and client events, and every forwarded event with its latency or drop reason.
  - It ends with a summary: presses sent and dropped per button, latency p50, p95 and max.

`serve` lives in ClickProbe so the controller code is not duplicated in a third tool.

### D12. Tests

- **Unit tests (`Core.Tests`):**
  - readers and encoders, including split and joined reads;
  - App Info edge cases;
  - device id;
  - every server rule, with a fake listener whose connections are in-memory, a fake advertiser and `FakeTimeProvider`: replacement, drop rules, the release-only-after-press rule, status triggers and the 30 s tick, write failure, haptic and unknown input;
  - the forwarder, with the fake controller transport from milestone 1;
  - the client and the pair counter.
- **Integration tests (`IntegrationTests`):** the real `TcpObcListener` on loopback with a fake advertiser and the fake controller transport. They cover:
  - Y and B press and release reaching the client as `01 01 01`/`01 01 00` and `01 02 01`/`01 02 00`;
  - A, Z and + sending nothing;
  - presses without a client being dropped, with no burst on connect;
  - a second client replacing the first;
  - 100 rapid alternating B states arriving as 100 pairs with no anomalies;
  - App Info with and without shift buttons;
  - a server restart on the same port, after which the client reconnects;
  - the preferred port held by another socket.

  The project's "ignore exit code 8" setting is removed. The integration tests share their fakes with the unit tests by linking the `TestSupport` files.

## Risks / Trade-offs

- [MyWhoosh frames `0x01` differently, for example expecting several pairs or a different read pattern] → One pair per message is the most compatible form (D1). The optional developer check looks at MyWhoosh with the server running, and milestone 4 verifies shifting in MyWhoosh.
- [Windows' `DnsServiceRegister` does not answer for the host name, or MyWhoosh resolves only IPv4] → The developer step checks discovery from the test client, which uses the same OS service. If MyWhoosh does not list the service, the fallback is to pass explicit addresses to the registration, a change inside the adapter only.
- [A second PC on the same network also runs OpenBikeClick with the same instance name] → The TXT `id` differs per PC. Windows renames a conflicting instance during probing. Acceptable for a POC whose app and MyWhoosh share one PC.
- [The firewall prompt is declined] → Loopback still works for the test client, but MyWhoosh may be blocked. The developer step says to allow private networks. The app (milestone 4) shows the firewall hint from the spec's error table.
- [Keep-alive or write failure misses a dead client for up to about 20 s] → Shifts in that window go to the dead socket. A new connection replaces it at once (D4), which covers the usual case of a MyWhoosh restart.
- [Latency measured in-app excludes the controller's own report tick of about 100 ms] → AC-2 is about in-app processing by definition. The tick is recorded as a known limit in click-reader.

## Verified

Verified on 11 December 2026 with the right-hand Click V2 (firmware 1.2.0) on Windows 11, with `ClickProbe serve --fast-link` and `ObcTestClient` on the same PC (tasks 8.1 and 8.2). The optional MyWhoosh check (8.3) was skipped; MyWhoosh is first tried in milestone 4. No bug was found, so no code changed.

| Topic | Verified |
|---|---|
| Discovery | The test client found "OpenBikeClick" through the Windows mDNS service with no arguments, on every start, at the PC's LAN address and port 47811 (not loopback). The first connect came after the full 5 s browse. |
| Messages | Y sent `01 01 01`/`01 01 00` and B `01 02 01`/`01 02 00`, one press and one release each. A, Z and + sent nothing. App Info from the client was read and logged. Device Status `02 <battery> 01` was sent on connect and every 30 s. |
| Client restart | A new client was accepted and received shifts; the server logged the old one as "closed by the client". |
| Server restart | On shutdown the client received `02 5A 00`, then the connection closed. A restarted server got port 47811 again, and the client reconnected by itself 12 s after the stop. |
| Controller drop | When the controller dropped the link, the client received `02 5A 00` and then `02 FF 00` (battery unknown while disconnected), both correct. |
| AC-4 | Over 11 groups at a normal pace, the controller reported 108 B presses; the server sent 108 and dropped 0; the test client counted 108 pairs with no anomalies. A shorter run gave 49, 49, 49. Two groups held one gap of about 2.2 s where the developer pressed, which fits a tap under the controller's report tick (deviation D-5). |
| AC-2 | Over 216 messages: p50 1.08 ms, p95 1.72 ms, max 9.83 ms. The maximum is always the first press after `serve` starts (8.22, 12.32 and 9.83 ms in three runs); every later message took under 2.7 ms. Warming up the send path at startup is left for the app (milestone 4). |
| Idle | In one run the controller dropped the link 117 s after connecting and 2 s after the last press, with its LED off; a press woke it. It did not recur in the 3.7-minute run that followed. Nothing is written to the controller after the handshake, so this is the controller's own behaviour; it is noted for the keep-awake work (FR-11). |
