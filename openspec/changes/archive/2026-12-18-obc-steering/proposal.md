## Why

The right-hand Zwift Click V2 has five buttons, and only Y and B do something. The spike `probe-button-map` showed that MyWhoosh 6.4.1.0 steers the rider when it receives OpenBikeControl Steer Left (`0x18`) and Steer Right (`0x19`), also while the button is held. No other OpenBikeControl action works during a ride. The developer asked on 16 December 2026 to steer with Z and A.

## What Changes

- Z steers left and A steers right. The app sends `0x18` or `0x19` on press and on release, so MyWhoosh steers for as long as the button is held.
- Plus still does nothing.
- When MyWhoosh's App Info does not list steer left or steer right, the window warns as it does today for shifting: a message bar "MyWhoosh did not report steering support", a caution state on the MyWhoosh card, and a warning row in the log. Steering is still sent.
- The log names the action: "Z pressed → steer left", "A released → steer right", with "Sent" and the latency, or the reason it was dropped.
- Code names that say "shift" for every button action are renamed, in a commit of their own that changes no behaviour.
- The test client and the probe name the two steering IDs.
- README.md, AGENTS.md and the probe's README describe steering.
- The design canvas shows two steering rows in the sample log, and the steering warning alone and together with the shifting warning.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `button-input`: the fixed assignment gains Z = steer left and A = steer right.
- `obc-server`: the button-state messages include steer left `0x18` and steer right `0x19`, and App Info without them gives a warning.
- `status-ui`: the live log shows steering like shifting; the steering warning appears as a message bar and on the MyWhoosh card.

## Impact

- `src/OpenBikeClick.Core`: `Input/ButtonAssignment.cs`, `Obc/ObcButtons.cs`, `Obc/ObcMessage.cs` (App Info), `Obc/ObcServer.cs` (warning), `Obc/ShiftForwarder.cs`, `Logging/ActivityLog.cs` and the renamed types.
- `src/OpenBikeClick.Presentation/StatusViewModel.cs`: the steering message bar and card state.
- Tests in `tests/OpenBikeClick.Core.Tests` and `tests/OpenBikeClick.IntegrationTests`.
- `tools/OpenBikeClick.ObcTestClient` and `tools/OpenBikeClick.ClickProbe`: names and documentation only.
- No change to the App project beyond renamed names, to the settings file, or to the OpenBikeControl messages other than the two new IDs.
