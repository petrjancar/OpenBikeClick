# Tasks

## 1. Click message decoding (design D2, D3; spec button-input)

- [x] 1.1 Add `Click/ProtobufReader` (varint, field number, wire type, skip unknown fields) with unit tests for single- and multi-byte varints, unknown fields and truncated input; verify the tests pass
- [x] 1.2 Add `Click/ClickUuids`, `Click/ClickV2Buttons` and `Click/ClickMessageDecoder` following the protocol hypothesis, with unit tests built from the documented frames: all released (`23 08 FF FF FF FF 0F`), each right-unit button pressed, two buttons pressed, battery (`19 10 50`), idle (`15`), vendor status (`FF 05 …`), unknown opcode and truncated button frame; verify the tests pass
- [x] 1.3 Add `Controllers/ZwiftAdvertisementClassifier` with unit tests for every device type byte in the hypothesis, the right-hand Click V2 as the only supported one, non-Zwift company IDs and too-short manufacturer data; verify the tests pass
- [x] 1.4 Move the "ignore exit code 8" setting from `tests/Directory.Build.props` into `tests/OpenBikeClick.IntegrationTests` only (D10); verify `dotnet test -c Release` exits with 0 and the full coverage commands from `AGENTS.md` report `OpenBikeClick.Core` at 80 % or more

## 2. Button events (design D4; spec button-input)

- [x] 2.1 Add `Input/ButtonEdgeDetector` with unit tests for press then release, repeated identical frames (no events), a 3 s hold with repeats (one press, one release), 100 rapid press/release pairs (100 of each), two buttons changing in one frame, and the first frame after connect as a baseline; verify the tests pass
- [x] 2.2 Add `Input/ButtonAssignment` (Y shift up, B shift down, A, Z and + no action) with unit tests for all five right-unit buttons; verify the tests pass

## 3. Controller connection (design D2, D6, D8; spec controller-connection)

- [x] 3.1 Add `Controllers/RawTrafficRecord` and `Controllers/RawDumpFormat` (D6) with unit tests for formatting and parsing every direction, a round trip, and a malformed line; verify the tests pass
- [x] 3.2 Add `IControllerTransport`, `IControllerConnection` and `ControllerSession` covering connect, subscribe, handshake with a 5 s timeout through `TimeProvider`, battery level or unknown, disconnect reporting, one connection at a time, writes limited to `ClickCommands`, and raw traffic events; add `Microsoft.Extensions.TimeProvider.Testing` (MIT) to the test project; unit-test every path with a fake transport and fake clock, including handshake timeout ("Controller handshake failed" with received bytes) and connect failure ("Could not connect; make sure the controller is not paired in another app"); verify the tests pass
- [x] 3.3 Add the WinRT adapters in `Controllers/WinRt/` following D8, marked `[ExcludeFromCodeCoverage]`; verify `dotnet build -c Release` has 0 warnings and the Core coverage gate still passes

## 4. ClickProbe (design D5, D6)

- [x] 4.1 Create `tools/OpenBikeClick.ClickProbe` (console, references Core), add it to `OpenBikeClick.slnx` and add `captures/` to `.gitignore`; implement `scan` and the usage text; verify `dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- --help` prints both commands and their options
- [x] 4.2 Implement `connect` with the GATT listing, battery and firmware revision, the three handshake variants, decoded events with timestamps, mapped actions and time since the last button frame, disconnect lines, `--reset-after`, `--minutes` and `--dump` writing to `captures/`; verify the build has 0 warnings and that a dump file written by the probe's formatter parses back with `RawDumpFormat` (unit test on the shared code)
- [x] 4.3 Document how to run ClickProbe (commands, what each prints, where captures go) in `tools/OpenBikeClick.ClickProbe/README.md`; verify every command in it matches the implemented options

## 5. Hardware capture session (developer steps)

- [x] 5.1 Developer step: make sure both Click V2 units are not connected to Zwift, Zwift Companion, MyWhoosh or a trainer; wake both and run `scan --seconds 20`; send back the console output
- [x] 5.2 Developer step: run `connect <right-unit address> --dump --minutes 6`; press Y, B, A, Z and + once each with about 2 s between presses; hold Y for 3 s; press B 20 times as fast as possible; then leave the controller untouched until the probe reports a disconnect, press one button about 10 s later while it is asleep, and wait until the probe reports that it is advertising again and has reconnected; send back the capture file and a note of what you did and when
- [x] 5.3 Developer step: run `connect <right-unit address> --dump --handshake plain --minutes 1` and the same with `--handshake extended`, pressing Y once in each; then run `connect <right-unit address> --dump --reset-after 50 --minutes 5` without touching the controller except one press of B after about 3 minutes; finally run `connect <left-unit address> --dump --minutes 2` and press its buttons a few times; send back all capture files
- [x] 5.4 Add the connection interval and fast-link request to `IControllerConnection`, `ControllerSession` and the WinRT adapter, and `--fast-link` with interval output to ClickProbe (design D11); unit-test the session with the fake connection; verify the tests pass and the build has 0 warnings
- [x] 5.5 Developer step: run `connect <right-unit address> --dump --fast-link --minutes 2`; after "Ready", press B about 20 times as fast as you can, wait about 5 s, then press B exactly 10 times at about 3 per second; send back the counts and whether the printed connection interval changed
- [x] 5.6 Developer step: run `connect <right-unit address> --dump --fast-link --minutes 3` and press B once every 20 s; send back the time of the first press, so the capture shows whether presses delay the idle drop with the fast link on (design D11)
- [x] 5.7 Developer step: run `connect <right-unit address> --dump --fast-link --minutes 3`, press B once about 30 s after "Ready" and then nothing until the drop; send back the press time, so the capture shows how long the link stays up after a single press (design D11)

## 6. Verify and record the protocol (design D1, D7, D9)

- [x] 6.1 Copy the captures into `tests/OpenBikeClick.Core.Tests/Fixtures/ClickV2/` with the Bluetooth addresses replaced by `00:00:00:00:00:00` and a note per file; add fixture replay tests: each of Y, B, A, Z and + maps to its action, the 3 s hold gives one press, the 20 fast presses give 20 presses and 20 releases, and the scan output classifies both units correctly; verify the tests pass and `git grep` finds no real device address
- [x] 6.2 Correct the decoder, classifier or handshake wherever the captures differ from the hypothesis, keeping the earlier unit tests in line with the verified protocol; verify all tests pass
- [x] 6.3 Add a "Verified protocol" section to this change's `design.md` (services, characteristics, handshake, encryption, message layout, button bits, how each unit and model is identified) and the keep-awake answer for FR-11 with measured timings and a recommendation for the reconnection change; update the spec deltas if verified behaviour differs; verify `openspec validate click-reader --strict` passes
- [x] 6.4 Developer step: run `connect <right-unit address> --minutes 2`, press Y and B, and confirm the probe prints "shift up" for Y, "shift down" for B and "no action" for A, Z and +; reply with "confirmed" or what differed

## 7. Pull request

- [ ] 7.1 Run `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`; verify every commit builds and passes
- [ ] 7.2 Push the branch and open the PR titled `feat: add click v2 reader and probe`; verify `build-test`, `commit-messages` and `pr-title` pass and the coverage summary shows `OpenBikeClick.Core` at 80 % or more

## Workflow follow-up

- Archive the change with `/opsx:archive` as the last commit of the PR (`docs(openspec): archive click-reader`); this merges the `controller-connection` and `button-input` requirements into `openspec/specs/`; wait for all checks to pass.
- Developer step: merge the PR on GitHub with a merge commit.
