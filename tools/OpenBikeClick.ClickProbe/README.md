# ClickProbe

ClickProbe is a console tool for inspecting a Zwift Click V2 over Bluetooth LE. It is used to verify the Click protocol on real hardware, measure how the controller behaves when idle, and record captures that become test fixtures. The controller does not need to be paired in Windows.

Before you start, make sure the controller is not connected to Zwift, Zwift Companion, MyWhoosh or a trainer. The controller accepts only one connection at a time.

Run the commands from the repository root:

```powershell
dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- --help
```

## scan

```powershell
dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- scan --seconds 20
```

Scans for the given number of seconds (default 15). Press a button on each controller to wake it. The first advertisement of each Zwift controller prints one line:

- the Bluetooth address, for example `C1:23:45:67:89:AB`;
- model and side, for example `Click V2 right`;
- `supported` or `not supported`: only the right-hand Click V2 is supported;
- signal strength (RSSI);
- the local name, which may show `(none yet)` until a scan response arrives;
- the manufacturer data as hex, starting with the company ID `4A 09`.

At the end, a summary lists every controller found, with its latest RSSI and name. The exit code is 2 when no controller was found.

## connect

```powershell
dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- connect C1:23:45:67:89:AB --dump
```

Options:

| Option | Meaning |
|---|---|
| `--dump` | Write raw dump lines to the console and to a capture file (see below). |
| `--handshake default\|plain\|extended` | `default` sends `"RideOn"` + `02 03`, `plain` sends `"RideOn"` only, `extended` sends the default and then `00 08 00` and `00 08 10`, 100 ms apart. |
| `--fast-link` | Ask Windows for a faster connection, with a shorter connection interval (design D11). |
| `--reset-after N` | Send the reset command (`0x18`) after N seconds without a button message. The controller reboots and advertises again. |
| `--minutes N` | Stop after N minutes (default 10). Ctrl+C stops earlier. |

What it prints, each line with a local timestamp:

1. "Waiting for … to advertise": press a button to wake the controller. After 30 seconds without an advertisement it gives up with "Controller not found".
2. The model and side found. A controller that is not supported is still connected, for diagnostics.
3. The GATT table: every service and characteristic with its properties and, where known, its name.
4. Battery level and firmware revision, or `unknown`, then the connection interval and whether a fast link was requested and granted. Later changes of the interval are printed too. Captures record the interval in `#` comment lines.
5. The handshake result:
   - "Handshake answered (…)" means it worked;
   - "Controller handshake failed; received: …" means it didn't. The probe keeps listening anyway, so the capture is still useful.
6. Button events with the mapped action, for example `Y pressed -> shift up`, `Z pressed -> steer left`, `Plus pressed -> no action`, `Y released`. Each event shows the time since the previous button message.
7. Battery, idle, vendor and unknown messages. Messages it cannot decode appear as "Ignored malformed message" with their hex.
8. "Disconnected: link dropped after … without a button message", counted from the last button message or from the connect, whichever came later. The probe then waits for the controller to advertise again, prints "Controller advertising again … after the drop" and reconnects.
9. With `--reset-after`, "Sent reset after … without a button message", counted the same way.
10. A summary: presses per button with their action, the number of link drops and the number of resets sent.

The probe writes only to the controller's command characteristic (Zwift sync RX), and only the handshake and reset commands. It never writes to a firmware-update service.

## serve

```powershell
dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- serve C1:23:45:67:89:AB --fast-link
```

Runs `connect` with the OpenBikeControl server next to it, so the Click can shift in MyWhoosh or in [ObcTestClient](../OpenBikeClick.ObcTestClient/README.md). Only the right-hand Click V2 can serve; for any other controller it stops with exit code 2.

Options are those of `connect` except `--handshake` and `--reset-after`, plus:

| Option | Meaning |
|---|---|
| `--port N` | Port to listen on, default 47811. When it is taken, the server uses a free port and prints "OBC warning: Port 47811 is in use". |
| `--map BUTTON=ID` | Forward a button as the given OBC button ID, on press and on release. BUTTON is `A`, `B`, `Y`, `Z` or `Plus`; ID is two hex digits, with or without `0x`. Repeat it for each button, for example `--map Plus=40 --map Y=10`. Unmapped buttons keep the app's assignment: Y and B shift, Z and A steer. |

Windows may ask once whether ClickProbe may use the network: allow it for private networks, or the client cannot connect.

What it prints, in addition to the `connect` lines:

1. "OBC server listening on port …, advertised as OpenBikeClick": the server is reachable and announced through mDNS.
2. "OBC client connected from …", the client's App Info, and "OBC client … disconnected: …" with the reason. A new client replaces the one connected before.
3. After each shift button event, `-> sent shift down pressed in 0.42 ms` with the time from the Bluetooth notification to the completed TCP write, or `-> dropped shift down pressed: no client connected` with the reason.
4. "OBC warning: …" for problems the server survives, such as "MyWhoosh did not report shift support" or "MyWhoosh did not report steering support" when the client's App Info leaves those buttons out.
5. In the summary: presses sent and dropped per button, and the latency p50, p95 and max over every message sent.

With `--dump`, the capture also records every OBC message as a comment line, such as `# obc out 01 02 01`.

With `--map`, the probe prints "Mapped buttons: A -> 0x18, …" after the server line, and each mapped event shows `-> sent 0x18 pressed in …` or why it was dropped. The button line above it still names the app's fixed assignment, for example `Plus pressed -> no action` or `Y pressed -> shift up`; only the `-> sent` line says what MyWhoosh received.

### Trying OBC actions in MyWhoosh

`--map` lets you find out what MyWhoosh does with the button IDs it lists in its App Info, beyond shifting (change `probe-button-map`). Close OpenBikeClick first: both advertise as "OpenBikeClick", and the Click accepts only one connection. Then run `serve` with each mapping below, start a free ride, and wait for "OBC client connected" and the App Info line. Press each mapped button once, then hold it for 2 s. In runs 2 and 3 Y is mapped, so shift with another controller, such as the MyWhoosh phone app.

| Run | Mapping | Where to try it |
|---|---|---|
| 1 | `--map Z=18 --map A=19 --map Plus=40` (steer left, steer right, camera view) | on a plain road, at a junction where MyWhoosh shows turn arrows, in a group |
| 2 | `--map Y=10 --map B=11 --map Z=12 --map A=13 --map Plus=14` (up, down, left, right, select) | while riding, in the pause or menu screen |
| 3 | `--map A=14 --map Z=15 --map Plus=16 --map Y=17` (select, back, menu, home) | while riding, in the pause or menu screen, in an end-of-ride or workout dialog |

For each ID and situation, note what MyWhoosh did, or "nothing".

## Captures

With `--dump`, every advertisement, notification, indication, read and write is printed as a raw dump line. The same lines go to `captures\<yyyyMMdd-HHmmss>-<model>-<side>.log`, or `captures\<time>-scan.log` for `scan`, in the current directory. The `captures\` folder is ignored by git.

Each line has four tab-separated fields: UTC timestamp, direction, source and hex bytes.

- The directions are `A` advertisement, `N` notification, `I` indication, `W` write, `R` read and `D` disconnect.
- The source is the characteristic UUID. For advertisements it is the device address, and the bytes start with the company ID.
- Lines starting with `#` are comments that describe the run.

```
# ClickProbe connect --handshake default --minutes 6
2026-12-10T18:02:11.482Z	N	00000002-19ca-4651-86e5-fa29dcdd09d1	23 08 BF FF FF FF 0F
```

Captures contain the controller's Bluetooth address. Send them as they are; the address is replaced before a capture is added to the repository as a test fixture.
