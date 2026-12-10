# Click V2 capture fixtures

Real ClickProbe captures from one right-hand and one left-hand Zwift Click V2 (firmware 1.2.0), recorded on 10 December 2026 for the click-reader change (tasks 5.2 and 5.3). The line format is described in `tools/OpenBikeClick.ClickProbe/README.md`.

Before the captures were added to this public repository, the following were replaced with zeros:
- the Bluetooth address;
- the two address bytes after the device type byte in advertisements;
- the serial strings that contain the address, in the device-info and vendor status messages;
- the content of the left unit's unlock challenge (`FF 03`).

| File | Run | What the developer did |
|---|---|---|
| `right-buttons-and-idle-drop.log` | `connect --dump --minutes 6` | Pressed Y, B, A, Z and + once each about 4 s apart (the first Y came right after connecting), held Y for about 3.8 s, pressed B quickly in a series (12 presses reached the controller's messages), pressed A once, then left it idle. The link dropped 64.8 s after the last button message. The controller advertised again 15.1 s later, the probe reconnected, and Y was pressed once. |
| `right-handshake-plain.log` | `connect --dump --handshake plain --minutes 1` | Pressed Y once. The reply echoes `"RideOn"`. |
| `right-handshake-extended.log` | `connect --dump --handshake extended --minutes 1` | Pressed Y once. `00 08 00` returns a device-info message (`3C 08 00 …`), `00 08 10` returns `3C 08 10`. |
| `right-idle-reset.log` | `connect --dump --reset-after 50 --minutes 5` | Touched nothing except one B press at about 22:52:01 local time. Five resets: each dropped the link (about 0.2 s, once 6.2 s) and the controller advertised again 2.5–2.8 s later without a button press. |
| `left-buttons.log` | `connect --dump --minutes 2` on the left unit | Pressed Up, Down, Right, Left and Minus once each, then left it idle. It sent its unlock challenge, still sent button messages, sent a battery message every 5 s, and did not drop the link within 98 s of idle. |
| `right-fast-presses.log` | `connect --dump --minutes 2` | Pressed B about 20 times as fast as possible, then, after about 7 s, probably exactly 10 times at about 3 per second. The controller reported 18 and 5 presses: taps shorter than its reporting tick of about 90 ms are not reported (design D11). |
