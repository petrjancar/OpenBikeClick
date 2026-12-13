## Context

ClickProbe `serve` connects to the Click, runs `ObcServer` with mDNS like the app, and forwards Y and B through `ShiftForwarder`. `ObcServer.SendButton` already accepts any button ID and keeps the press and release pairing per ID. MyWhoosh 5.7.0 lists `01 02 03 10-19 40` in its App Info (logs of 11 and 12 December 2026). The OpenBikeControl protocol (MIT) defines `0x10`-`0x17` as Up, Down, Left, Right, Select, Back, Menu and Home, `0x18`/`0x19` as digital in-game steering, `0x40` as Camera View (`0x01` = pressed) and `0x03` as an analogue gear number, where a plain press is a no-op.

## Goals / Non-Goals

**Goals:**

- Let the developer send any OBC button ID to MyWhoosh while riding, from the Click itself.
- Record what MyWhoosh does with each listed ID, in a form the next change can cite.

**Non-Goals:**

- Any change to the app or to the fixed assignment.
- Sending analogue values, such as Gear Set with a gear number.
- A keyboard or GUI sender.

## Decisions

### D1. Mapping on the Click inside ClickProbe `serve`, not a new keyboard tool

The test happens while MyWhoosh is full screen and has the keyboard focus, so key presses in a console window would go to MyWhoosh instead. The Click's own buttons reach the probe whatever window is in front, and they behave the way the feature would: the same BLE events, the same press and release timing. `serve` already has the server, the controller session and the event printing, so the change is a few dozen lines.

Alternative: a new console tool that sends an ID on a key press. Rejected because of the focus problem. A global keyboard hook or a timed send would work around it, but either adds more code than the mapping.

### D2. Only A, Z and + can be mapped

Y and B keep shifting, so the developer can ride normally during the test. IDs are given as two hex digits, the way MyWhoosh's App Info is logged. Mapping the same Click button twice, mapping Y or B, an unknown button name, or an ID that is not two hex digits is an argument error, which exits with 1 and prints the usage.

### D3. Forwarding like `ShiftForwarder`, inside the probe

The probe subscribes to the session's button events. For a mapped button it calls `ObcServer.SendButton(id, pressed, receivedTimestamp)` on both press and release. The code stays in the tool, because the app's assignment is decided only after the findings. If the next change needs a mapped forwarder in Core, it will move there with its unit tests.

### D4. Findings live in this design

The developer sends back what MyWhoosh did for each ID and situation. Before archiving, a "Findings" section is added below, with the MyWhoosh version, a table of ID, situation and effect, and anything surprising. Examples are "nothing", "only at a junction" or a repeat while held. The archived change is then the reference for the assignment change.

## Risks / Trade-offs

- [The tool code has no unit tests: the tools have no test project, as in the earlier tool changes] -> The argument rules are checked by running the probe with valid and invalid `--map` values (task 1.2). Forwarding goes through `ObcServer`, which is already tested, and is checked by the developer run.
- [The app and the probe both advertise "OpenBikeClick", and the Click accepts only one connection] -> The test plan says to close OpenBikeClick first.
- [MyWhoosh's effect may depend on context, such as junctions, menus or the end of a workout] -> The test plan lists the situations to try for each ID.
- [A held steer or navigation button might repeat in MyWhoosh] -> The test plan asks for a short press and a 2 s hold for `0x18` and `0x19`.
