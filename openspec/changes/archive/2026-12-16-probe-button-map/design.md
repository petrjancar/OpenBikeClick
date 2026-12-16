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

### D2. Every button of the right unit can be mapped

The first version mapped only A, Z and +, so that Y and B kept shifting. The developer asked on 16 December 2026 to use Y and B too, and shifts from the MyWhoosh phone app during the test. Five buttons cover the 11 IDs in three runs instead of four, and let one run hold all four directions and Select. A mapped Y or B sends only its mapped ID, never a shift as well. An unmapped Y or B shifts as before.

IDs are given as two hex digits, the way MyWhoosh's App Info is logged. Mapping the same Click button twice, an unknown button name, or an ID that is not two hex digits is an argument error, which exits with 1.

### D3. Forwarding inside the probe, in place of `ShiftForwarder`

`ShiftForwarder` always sends the shifts, so it cannot run next to a mapped Y or B. The probe therefore forwards the button events itself: the mapped ID when there is one, otherwise `ShiftForwarder.ButtonFor`. It also passes on the battery and the readiness, as `ShiftForwarder` does. The code stays in the tool, because the app's assignment is decided only after the findings. If the next change needs a mapped forwarder in Core, it will move there with its unit tests.

Alternative: give `ShiftForwarder` a map. Rejected for the spike because it changes the app's code.

### D4. Findings live in this design

The developer sends back what MyWhoosh did for each ID and situation. Before archiving, a "Findings" section is added below, with the MyWhoosh version, a table of ID, situation and effect, and anything surprising. Examples are "nothing", "only at a junction" or a repeat while held. The archived change is then the reference for the assignment change.

## Risks / Trade-offs

- [The tool code has no unit tests: the tools have no test project, as in the earlier tool changes] -> The argument rules are checked by running the probe with valid and invalid `--map` values (task 1.2). Forwarding goes through `ObcServer`, which is already tested, and is checked by the developer run.
- [`serve` no longer runs the app's `ShiftForwarder`, so it no longer exercises that class] -> The app itself does, and the class has its own tests.
- [The app and the probe both advertise "OpenBikeClick", and the Click accepts only one connection] -> The test plan says to close OpenBikeClick first.
- [MyWhoosh's effect may depend on context, such as junctions, menus or the end of a workout] -> The test plan lists the situations to try for each ID.
- [A held steer or navigation button might repeat in MyWhoosh] -> The test plan asks for a short press and a 2 s hold for `0x18` and `0x19`.

## Findings

Reported by the developer on 16 December 2026, MyWhoosh 6.4.1.0 from the Store.

| ID | Main menu before a ride | While riding | Junction that asks for a direction | Menu opened during a ride |
|---|---|---|---|---|
| `0x10`-`0x13` Up, Down, Left, Right | move between the tiles, but nothing shows which tile is selected | nothing | nothing | nothing seen |
| `0x14` Select | activates the selected tile | nothing | nothing | run 3: activates an item; run 2: nothing seen |
| `0x15` Back | nothing seen | nothing | not reported | nothing |
| `0x16` Menu | nothing seen | nothing | not reported | nothing |
| `0x17` Home | nothing seen | nothing | not reported | nothing |
| `0x18` Steer Left, `0x19` Steer Right | nothing | steer the rider, with repeated presses and while held | steer the rider, but do not change the chosen direction | not reported |
| `0x40` Camera View | nothing | nothing | not reported | not reported |

- **The IDs were sent.** The probe output shows `0x15`-`0x19` and `0x40` sent on press and on release, each in under 0.5 ms. MyWhoosh shows no reaction to `0x15`, `0x16`, `0x17` and `0x40`, although its App Info lists them.
- **Steering follows the hold.** The log has holds of 2.3 s and 3.0 s as one press and one release each, so the app needs no repeats.
- **Z is the left button and A the right one.** Run 1 mapped A to Steer Left and Z to Steer Right, so the sides felt swapped. The natural assignment is Z = `0x18` and A = `0x19`.
- **The junction choice is not reachable with the listed IDs.** MyWhoosh shows the directions as tiles with the chosen one highlighted. The keyboard's left and right arrows and a mouse click change it, but `0x12`, `0x13`, `0x18` and `0x19` do not.
- **Not known:** why `0x14` behaved differently in the two runs in the menu opened during a ride, and whether `0x40` reacts to the app-specific values `0x02`-`0x1F`, which the probe does not send.

Of the actions MyWhoosh lists, only steering is useful on the free buttons during a ride.

The developer also tried MyWhoosh's keyboard keys during a ride on the same day:

| Key | Effect |
|---|---|
| Left arrow, Right arrow | steer the rider; at a junction, change the chosen direction |
| A, D | steer the rider; their effect at a junction was not reported |
| K, I | shift up, shift down |
| U | hide or show the interface |

No key for the camera was found. So the arrow keys do what `0x18` and `0x19` do, and also choose the direction at a junction.

**Decision (developer, 16 December 2026):** the app sends actions to MyWhoosh only through OpenBikeControl, never as simulated key presses. The junction choice, the camera and other actions wait until MyWhoosh supports them over OpenBikeControl.
