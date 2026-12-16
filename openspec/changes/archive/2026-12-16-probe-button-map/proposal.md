## Why

MyWhoosh's App Info lists OpenBikeControl buttons beyond shifting: `0x03` Gear Set, `0x10`-`0x17` navigation, `0x18`/`0x19` Steer Left/Right and `0x40` Camera View. The free buttons A, Z and + of the right-hand Click V2 could send some of them, but nobody knows what MyWhoosh does with each ID: steering could pick a junction turn, change lane or do nothing. No tool can send these IDs to MyWhoosh today. ObcTestClient stands in for MyWhoosh, and ClickProbe `serve` forwards only shift up and shift down. This spike adds that ability to ClickProbe, so the developer can try each ID in MyWhoosh and the next change can decide the assignment from facts.

## What Changes

- ClickProbe `serve` gains `--map BUTTON=ID`, repeatable. BUTTON is `A`, `B`, `Y`, `Z` or `Plus`, and ID is an OBC button ID as two hex digits, with or without `0x`, for example `--map A=18 --map Z=19 --map Plus=40`. A mapped button sends its ID when pressed and when released, through the same OBC server as the shifts. Y and B keep shift up and shift down unless they are mapped.
- The probe prints each mapped event with what was sent or dropped, and the summary counts the mapped IDs next to the shifts.
- The ClickProbe README documents `--map` and the test plan: which IDs to try, in which situations, and what to report.
- The developer's findings are recorded in this change's `design.md`, so the next change can cite them.
- The app does not change: its fixed assignment (Y up, B down) and its specs stay as they are.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. Developer tooling only (`skip_specs: true`).

## Impact

- `tools/OpenBikeClick.ClickProbe`: `ProbeArguments`, `ServeMonitor`, README.
- No change to `src/` or to the installer.
- Developer time: three short runs in MyWhoosh with the Click (task 2.1).
