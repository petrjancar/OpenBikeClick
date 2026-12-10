# Design

## Context

`OpenBikeClick.Core` is empty; the solution, CI and the Core coverage gate exist (change `bootstrap-repo`). Tests run on the Microsoft Testing Platform; `tests/Directory.Build.props` currently ignores exit code 8 (no tests) for both test projects.

The agent cannot operate hardware. Everything that needs the Click V2 is a developer step: the developer runs ClickProbe and sends back capture files.

Public reverse-engineering work gives a strong starting hypothesis for the Click V2 protocol (see "Protocol hypothesis" below). It was collected as facts only, in our own words. Sources: three MIT-licensed Windows bridges (thomaschampagne/zwiftboard, AntoineGDX/zwift-click-mywhoosh, cmdl-dev/Zwift-Click-V2-Universal-PC-Controller), BikeControl (not MIT), benoitzelsmann/swift-click (GitHub now shows GPL-3.0), ajchellew/zwiftplay (no licence) and Makinolo's blog. No code from any of them is copied; MIT sources could be reused with attribution, but the decoder is small enough to write from the facts.

## Goals / Non-Goals

**Goals:**
- Turn the hypothesis into a verified protocol description with as few hardware sessions as possible: one capture session with the hypothesis implemented, one follow-up only if the captures disagree.
- Put everything that is not hardware access into pure, tested Core code, so milestone 2 can reuse it unchanged.
- Answer FR-11 (keep-awake) with measurements, and describe what it means for reconnection.

**Non-Goals:**
- Automatic reconnection, PC sleep and resume handling, persistence of the selected device (later changes).
- Supporting the left-hand Click V2 or other Zwift controllers beyond identifying them.
- A logging framework; the probe writes to the console and a capture file, and Core exposes events.

## Protocol hypothesis (to be verified in task group 5)

Marked C (confirmed by two or more sources) or L (one source).

| Topic | Hypothesis |
|---|---|
| Advertisement | Manufacturer data with company ID `0x094A` (Zwift). First data byte is the device type: `0x0A` Click V2 right, `0x0B` Click V2 left, `0x09` Click V1, `0x02`/`0x03` Play right/left, `0x07`/`0x08` Ride right/left (C). Local name "Zwift Click" (L). |
| GATT | Characteristics with base UUID `0000xxxx-19ca-4651-86e5-fa29dcdd09d1`: `0x0002` async (notify, button and status frames), `0x0003` sync RX (write, commands), `0x0004` sync TX (indicate, replies) (C). Parent service UUID unclear (`0xFC82` or `00000001-19ca-…`), so characteristics are matched by UUID across all services. Battery Service `0x180F`/`0x2A19` and Device Information `0x180A` are readable (C). The right unit also exposes a firmware-update (OAD) service, which must never be written (L). |
| Handshake | Write `"RideOn"` + `02 03` to sync RX; the controller answers `"RideOn"` on sync TX (C/L). No key exchange and no encryption on firmware 1.1 and 1.2 (C). The right unit is never locked; the left unit needs a server-signed unlock, which this project does not do (C). |
| Messages | First byte is the opcode: `0x23` button state (protobuf, field 1 = 32-bit bitmap), `0x19` battery (protobuf field 2 = percent), `0x15` idle, `0xFF` vendor status (C). |
| Buttons | Bitmap is active-low (bit 0 = pressed); all released is `23 08 FF FF FF FF 0F`. Right unit: A `0x10`, B `0x20`, Y `0x40`, Z `0x80`, + `0x1000` (C). Frames arrive on press and release and may repeat (C). |
| Idle | The controller drops the link about 60–65 s after its last button frame and is unreachable for about 30–40 s (C). No tested write resets that watchdog. A single `0x18` byte on sync RX reboots the unit, which re-advertises within seconds; other bridges do this at 45–55 s of idle (C). |
| Connection | One central at a time; no Windows pairing needed (C). |

## Verified protocol

Verified on 10 December 2026 with both units of one Click V2 pair, firmware 1.2.0, on Windows 11 (tasks 5.1–5.7). Task 6.4 was confirmed from the same runs: after the decoder fix, Y printed "shift up" and B "shift down"; A, Z and + printed "no action" in the 5.2 run, and their mapping did not change afterwards. Captures are in `tests/OpenBikeClick.Core.Tests/Fixtures/ClickV2/`. Where nothing else is said, the hypothesis above was right.

| Topic | Verified |
|---|---|
| Advertisement | Manufacturer data `4A 09 <type> <last two address bytes>`: company ID `0x094A`, then the device type (`0x0A` right, `0x0B` left), then the last two bytes of the Bluetooth address. The local name "Zwift Click" comes in the scan response, so the first advertisement often has no name; identification uses the type byte only. The address stays the same across idle drops and resets. |
| GATT | Service `0xFC82` holds `0x0002` async (Notify), `0x0003` sync RX (WriteWithoutResponse only), `0x0004` sync TX (Read, Indicate), and `0x0100`, `0x0101`, `0x0102` (the firmware-update characteristics, never written). Battery Service `0x180F`/`0x2A19` (Read, Notify) and Device Information `0x180A` with firmware revision `0x2A26` ("1.2.0") are readable without pairing or encryption. Both units have the same table. |
| Handshake | `"RideOn" 02 03` and plain `"RideOn"` are both echoed back unchanged on sync TX within 30–120 ms. The extended variant's `00 08 00` is answered with a device-information message (`3C 08 00 …`, containing "Zwift Click2" and the serial, which is the address as ASCII hex) and `00 08 10` with `3C 08 10`; nothing else changes, so the app uses the default handshake. No encryption. |
| Messages | `0x23` button state and `0x19` battery as in the hypothesis. Right after connecting, the controller sends one `0x2A` message (contents unknown, ignored). The left unit also sends `0xFF 05` vendor status (with the serial) and an `0xFF 03` unlock challenge, which is not answered; it keeps sending buttons anyway. |
| Buttons | Active-low bitmap, all released `23 08 FF FF FF FF 0F`. Right unit: A `0x10`, B `0x20`, Y `0x40`, Z `0x80`, + `0x1000`. Left unit: Left `0x01`, Up `0x02`, Right `0x04`, Down `0x08`, − `0x100`. These are bits of the decoded protobuf value, not of the raw bytes. After every change the controller repeats the state about every 90–135 ms for about 1 s. Holding Y for 3.8 s gave one press. |
| Report tick | While buttons are active, the controller reports on its own tick of about 100 ms, whatever the connection interval (15 or 45 ms, design D11). Taps that start and end between two reports are never sent: about 20 fast presses gave 18 and 14 reports in two runs. At a normal pace, 11 of 11 presses arrived, none doubled. |
| Idle drop | The right unit drops the link 61–65 s after its last button message (four runs; one outlier at 38.7 s after a fast burst). Any press restarts that timer: B once every 20 s kept the link for 3 minutes. It then sleeps until a button is pressed. The left unit sends a battery message every 5 s and did not drop within 98 s. |
| Wake | The press that wakes a sleeping unit is not delivered as a button message. With the fast link, the unit advertised 3.6 s after that press and was ready after 4.9 s. |
| Reset | `0x18` on sync RX drops the link about 0.2 s later; the unit advertises again 2.5–2.8 s later without a press. Without the fast link, it was ready again about 6 s after the reset. Whether a press during that window is lost was not measured. |
| Connection | Windows needs no pairing. Uncached service discovery takes about 3 s at the default interval of about 45 ms and about 1.1 s with a throughput-optimized link (15 ms). |
| Battery | The left unit's battery characteristic read 100 % while its `0x19` messages said 90 %; the right unit agreed (90 %). The app shows the `0x19` value when one has arrived. |

### Keep-awake answer (FR-11)

The controller cannot be kept awake by any write other than the `0x18` reset, which reboots it. Without help, the link drops after about 61 s without a press, and the next press only wakes the unit: that shift is lost, and shifting works again about 5 s later with the fast link (about 7 s without it).

Recommendation for the reconnection change:
1. Always request the fast link. It cuts every connect by about 2 s, which is what keeps recovery within AC-5's 5 s.
2. Start reconnecting as soon as the link drops, and keep scanning until the controller advertises.
3. Use the reset as keep-awake, at 30 s without a button message: below the shortest drop seen (38.7 s), so the unit never sleeps and no press is lost to a wake-up. The cost is an offline window of about 4 s per idle 30 s; that change must measure whether a press in that window is lost and compare it with letting the unit sleep.
4. Show the rider when the controller is reconnecting, so a lost press is not a mystery.

### Known limit for AC-4

Taps shorter than one report tick (about 100 ms) are not sent by the controller and cannot be counted. AC-4 is therefore tested with presses that the controller reports; the button-input spec already says so ("the controller reports 100 alternating pressed and released states").

## Decisions

### D1. Hypothesis first, then one capture session

Core implements the hypothesis now, with unit tests built from the documented example frames. ClickProbe is written so that one developer session captures everything needed to confirm or correct it: the full advertisement, the GATT table, the handshake reply, every button, idle behaviour and the reset experiment. The captures then become test fixtures, and any difference from the hypothesis is fixed in the decoder and recorded in the "Verified protocol" section added to this document.

Alternative: a purely generic probe first, decoder afterwards. Rejected: it needs a second hardware session for the decoder and gains nothing, because the hypothesis is well supported.

### D2. Core layout

```
src/OpenBikeClick.Core/
  Controllers/   ControllerModel, ControllerSide, AdvertisementInfo
                 ZwiftAdvertisementClassifier   (pure: manufacturer data -> model, side, supported)
                 IControllerTransport, IControllerConnection   (scan, connect, subscribe, write, read)
                 ControllerSession              (connect -> subscribe -> handshake -> events; uses TimeProvider)
                 RawTrafficRecord, RawDumpFormat (pure: format and parse dump lines)
  Controllers/WinRt/  WinRtControllerTransport, WinRtControllerConnection   (thin adapters)
  Click/         ClickUuids, ClickCommands      (handshake and reset bytes)
                 ClickMessageDecoder            (pure: bytes -> ButtonState | Battery | Status | Unknown)
                 ProtobufReader                 (minimal varint/field reader)
                 ClickV2Buttons                 (bitmap -> set of buttons)
  Input/         ButtonEdgeDetector             (state changes -> press/release events with receive time)
                 ButtonAssignment               (button -> ShiftUp | ShiftDown | None)
```

Everything outside `Controllers/WinRt/` is pure or depends only on the interfaces and `TimeProvider`, so it is unit-tested. The WinRT adapters contain no logic and are marked `[ExcludeFromCodeCoverage]`, as the POC spec's testability rules intend; the coverage gate then measures the logic.

### D3. No Google.Protobuf

The Click messages use only two or three varint fields. A minimal reader (varint, field number, wire type, skip unknown fields) is about 40 lines, fully tested, and avoids a dependency plus generated code. If verified messages turn out to need nested or length-delimited fields beyond that, the reader is extended; `Google.Protobuf` (BSD-3-Clause) remains the fallback.

### D4. Button events come from state changes only

`ButtonEdgeDetector` keeps the last decoded state and emits press and release events for each bit that changed, in one pass per message. Repeated identical frames therefore produce nothing (FR-2), every change produces its event (FR-5), and several buttons changing in one frame each get an event. There is no debounce. Each (re)connect starts from "all released". An earlier version treated the first frame as a baseline, but the controller sends nothing until a button changes, so that frame is already a press; the task 5.2 capture showed the first press after connecting, and the first press after the reconnect, being lost.

### D5. ClickProbe commands

`tools/OpenBikeClick.ClickProbe` (console, references Core, no extra dependencies; arguments parsed by hand):

- `scan [--seconds N]`: active scan; prints every Zwift advertisement once per address with model, side, supported flag, RSSI, local name and the full manufacturer data as hex.
- `connect <address> [--dump] [--handshake default|plain|extended] [--reset-after N] [--minutes N]`:
  - connects, lists every service and characteristic with properties (uncached discovery);
  - reads battery level and firmware revision;
  - performs the chosen handshake variant (`default` = `"RideOn"` + `02 03`; `plain` = `"RideOn"`; `extended` = default followed by `00 08 00` and `00 08 10`, 100 ms apart) and prints the reply;
  - prints each decoded event with a timestamp, the mapped action and the time since the last button frame;
  - first waits up to 30 s for an advertisement of the address and prints the model and side (a controller that is not supported is still connected, for diagnostics);
  - prints disconnects with a timestamp and the time since the last button message, then waits for the controller to advertise again, prints how long that took and reconnects. This diagnostic loop measures idle drops and wake-up times in one run; it is not the app's reconnection logic;
  - when the handshake is not answered, reports "Controller handshake failed" with the received bytes and keeps listening, so a wrong handshake hypothesis still yields a useful capture;
  - `--reset-after N` writes the `0x18` reset after N seconds without a button frame, for the keep-awake experiment;
  - stops after `--minutes` (default 10) or Ctrl+C.
- With `--dump`, every advertisement, notification, indication and write is also written as a dump line to `captures/<yyyyMMdd-HHmmss>-<model>-<side>.log` (git-ignored).

### D6. Dump line format, shared by probe and tests

One line per event, tab-separated: UTC timestamp with milliseconds, direction (`A` advertisement, `N` notification, `I` indication, `W` write, `R` read, `D` disconnect), source, hex bytes. The source is the characteristic UUID; for `A` it is the device address, and the bytes are the manufacturer data with its little-endian company ID first (`4A 09 0A …`); for `D` source and bytes are empty. Lines starting with `#` are comments, used for a capture header. Example: `2026-12-10T18:02:11.482Z	N	00000002-19ca-4651-86e5-fa29dcdd09d1	23 08 BF FF FF FF 0F`. `RawDumpFormat` formats and parses it; fixture tests replay captured files through the decoder and edge detector.

### D7. Captures become fixtures, without the device address

Developer captures are copied to `tests/OpenBikeClick.Core.Tests/Fixtures/ClickV2/` with the Bluetooth address replaced by `00:00:00:00:00:00`, because the repository is public. The manufacturer data repeats the last two address bytes after the device type byte (task 5.1: `4A 09 0A 09 94` for an address ending `09:94`), so those two bytes are replaced by `00 00` as well. The device-info reply to the extended handshake (`3C 08 00 …`, task 5.3) carries the address as ASCII hex in its serial strings; those characters are replaced by `0`. Each fixture has a short companion note of what the developer did (for example "pressed Y, B, A, Z, + once each, then held Y for 3 s").

### D8. WinRT adapter rules

From the public reports of Windows implementations:
- Discovery uses `BluetoothLEAdvertisementWatcher` in active scanning mode, filtered on company ID `0x094A`.
- Connect only after a fresh advertisement from that address, never blindly by address to a sleeping unit (reported to leak GATT sessions and wedge the stack).
- Service discovery uses uncached mode and is retried once when the expected characteristics are missing; characteristics are matched by UUID across all services.
- Writes to sync RX use write-without-response when offered, otherwise write-with-response.
- A link drop is detected by `ConnectionStatusChanged` or by a failed write, whichever comes first.
- All objects of a connection are disposed on disconnect.

### D9. Keep-awake investigation (FR-11)

The capture session measures, for the right-hand unit alone and with the left unit also on: time from the last button frame to the link drop, time until the controller advertises again, and whether a press during that gap wakes it. It then repeats with `--reset-after 50` to see how long a reset takes and whether a press during the reset is lost. The result goes into the "Verified protocol" section with a recommendation for the later reconnection change; this change only measures.

If the drop is confirmed, it matters for the product: a rider who does not shift for a minute loses the link, and AC-5 ("restored within 5 s of the controller waking") becomes the critical path. The recommendation must say whether a press that wakes the controller can still produce a shift.

### D10. Test exit code 8

`Core.Tests` gets real tests in this change, so the "ignore exit code 8" setting moves from `tests/Directory.Build.props` into the `IntegrationTests` project only; milestone 2 removes it there.

### D11. Connection interval experiment (FR-5, AC-4)

A repeated fast-press run (10 December 2026) showed the controller itself missing quick taps: about 20 fast presses gave 18 reports, and about 10 steady presses gave 5. Every reported change became exactly one press, so nothing was lost in our code. While buttons are active, the controller reports on a tick of about 90 or 135 ms (multiples of about 45 ms), and every reported press lasted one or two ticks. A tap that starts and ends between two ticks is never reported.

Hypothesis: the tick follows the Bluetooth connection interval, which Windows chooses. Windows 11 lets an app request a throughput-optimized connection and read the actual interval. `IControllerConnection` therefore gets three members:
- the current interval;
- an interval-changed event;
- a fast-link request.

`ControllerSessionOptions.FastLink` requests the faster connection right after connecting. ClickProbe prints the interval and its changes, also as `#` comments in captures, and gets a `--fast-link` option. If the experiment shows shorter ticks and fewer lost taps, the app requests the fast link too; otherwise the limit is recorded as a known limit for AC-4.

Result (task 5.5, 10 December 2026): Windows granted a 15 ms interval, but the average time between button reports stayed at 103 ms, the same as with the default interval of about 45 ms. The tick is the controller's own, at about 10 reports per second; the connection interval only rounds it. So the fast link does not prevent lost taps, and taps shorter than about 100 ms are a hardware limit for AC-4. The fast link did make service discovery about three times faster (about 1.1 s instead of 3 s), which helps AC-5. In the same run the link dropped after only 38.7 s idle instead of about 65 s.

Follow-up run (10 December 2026, fast link, no presses): the link dropped 60.9 s after the connect, and again 60.8 s after the reconnect. The 38.7 s drop was also 61.3 s after its connect, although B had been pressed 9–22 s after connecting. In the 5.2 run without the fast link, presses did delay the drop (121.9 s after the connect, 64.8 s after the last button message). Task 5.6 (fast link, B once every 20 s for about 3 minutes, 9 presses from 9.5 s after the connect) had no drop at all, so presses do keep the link alive with the fast link on. The 5.2 run already showed the same without the fast link. Task 5.7 (fast link, one B press 31 s after the connect, then nothing) dropped 61.6 s after the last button message and 93.6 s after the connect, so a single press restarts the controller's idle timer. The 5.5 drop, 38.7 s after the last button message, stays the only short one; it followed a fast burst, and its cause is unknown.

The press that wakes a sleeping controller is not delivered. Y pressed 11.6 s after a drop made the controller advertise 3.6 s later and be ready 4.9 s after the press, with the fast link, but no button message for it arrived.

## Risks / Trade-offs

- [The hypothesis is wrong for the developer's firmware (for example, a newer firmware hides the service until unlocked, as reported for Zwift Ride 1.3+)] → The probe lists the whole GATT table and dumps everything, so one session shows what is different. The decoder change then follows the captures.
- [The idle drop cannot be avoided] → Measured and documented here; reconnection speed becomes the main design goal of the later recovery change. The POC spec already names fast reconnection as the primary solution.
- [The `0x18` reset harms the controller] → Other bridges use it routinely, and it is opt-in in the probe only. The OAD firmware-update service is never written.
- [Captures in a public repo reveal device addresses] → Addresses are replaced in fixtures (D7); raw captures stay in the git-ignored `captures/` folder.
- [WinRT adapters are excluded from coverage] → They contain no decisions; their behaviour is checked at the hardware stop point.

## Open Questions

All answered by the capture session (see "Verified protocol"), without changing the approach. Left for the reconnection change: whether a press during a reset is lost, and what caused the one drop at 38.7 s.
