# Tasks

## 1. Spec corrections (proposal)

- [x] 1.1 In docs/poc-spec.md, add deviation D-5 (AC-4 counts the presses the controller reports; taps shorter than its ~100 ms report tick are never sent, see the archived click-reader design, "Known limit for AC-4") and correct the swift-click licence to GPL-3.0 in the Purpose section and the References table; verify the Deviations table renders and no other text changes

## 2. OBC protocol (design D1, D2; spec obc-server)

- [x] 2.1 Add `Obc/ObcButtons` (`0x01` shift up, `0x02` shift down) and `Obc/ObcMessages`:
  - encode button state (one pair), Device Status and App Info;
  - decode App Info into app id, version and button list, with `SupportsShifting` (count 0 means all buttons).

  Add unit tests for `01 01 01`, `01 02 00`, `02 5A 01`, `02 FF 00`, the protocol's App Info example, count 0, empty strings, non-ASCII UTF-8 and strings longer than 32 bytes. Verify the tests pass.
- [x] 2.2 Add `Obc/ObcStreamReader` with a client-to-server table and a server-to-client table. Add unit tests for:
  - a message split across reads, byte by byte;
  - several messages in one read;
  - haptic (4 bytes) followed by App Info;
  - App Info with a format version other than 1;
  - an unknown type followed by a valid message in the next read (logged and discarded, D2);
  - `0x01` and `0x02` in the server-to-client direction.

  Verify the tests pass.

## 3. OBC server (design D3, D4, D8; spec obc-server)

- [x] 3.1 Add `Obc/IObcListener`, `Obc/IObcConnection` and `Obc/IServiceAdvertiser` with the records they use (listening result with the actual port and a preferred-port-in-use flag; the service advertisement with instance name, port and TXT records). Add test fakes in `TestSupport`: an in-memory listener and connection that tests can feed and read, and a recording advertiser. Verify the build has 0 warnings.
- [x] 3.2 Add `Obc/ObcServer`, the single-writer loop of D3, with `TimeProvider`:
  - start: listen, then advertise with the six TXT records; stop: stop advertising, close the client, stop listening;
  - one client at a time, replaced by a new one (D4);
  - send a button event or drop it, with the release-only-after-press rule;
  - write failure and read end both mean the client is gone;
  - App Info is kept per connection, with the shift-support warning;
  - haptic is ignored; unknown input is logged as hex;
  - Device Status on connect, on change, and every 30 s;
  - events for listening (with the port-in-use report), client connected and disconnected, App Info, warning, sent (with latency), dropped (with reason), and raw traffic as hex.

  Add unit tests for every scenario of the obc-server spec except mDNS discovery and the development test client, using the fakes and `FakeTimeProvider`. Verify the tests pass and the build has 0 warnings.

## 4. Windows adapters (design D5, D6, D7; spec obc-server)

- [x] 4.1 Add `Obc/TcpObcListener`: an IPv6 dual-mode socket on `IPv6Any`, preferred port 47811 with fallback to port 0 on `AddressAlreadyInUse`, and `NoDelay` plus keep-alive (10 s idle, 2 s interval, 5 probes) on accepted sockets. Add `Obc/ObcDeviceId` (pure derivation, D7) and a one-line `MachineGuid` registry reader. Add unit tests for the id: 12 lowercase hex characters, stable for the same input, different for different inputs, with the computer-name fallback. Verify the tests pass.
- [x] 4.2 Add `Microsoft.Windows.CsWin32` (check the licence is MIT in the package metadata; latest stable version) to `Directory.Packages.props` and Core, with a `NativeMethods.txt` for the DNS service API. Add `Obc/Windows/DnsServiceAdvertiser` (`DnsServiceRegister`, `DnsServiceDeRegister`) and `Obc/Windows/DnsServiceBrowser` (`DnsServiceBrowse`, `DnsServiceResolve`) behind `IServiceAdvertiser` and `IServiceBrowser`, marked `[ExcludeFromCodeCoverage]`. Verify the build has 0 warnings and the package adds no runtime assembly to Core's output.

## 5. Shift forwarding (design D9; spec obc-server)

- [x] 5.1 Add `ReceivedTimestamp` (`TimeProvider.GetTimestamp()`, taken first in the notification handler) to `ControllerButtonEvent`, and update the milestone 1 tests that build these events. Verify all existing tests still pass.
- [x] 5.2 Add `Obc/ShiftForwarder`: it maps `ShiftUp` to `0x01` and `ShiftDown` to `0x02`, ignores `None`, and feeds the session's ready state and battery into Device Status. Add unit tests with the fake controller transport and the in-memory listener: Y and B reach the client as press then release; A, Z and + send nothing; latency is reported from `ReceivedTimestamp`; a controller drop sends status `00`; a battery change sends the new value. Verify the tests pass and Core coverage stays at 80 % or more with the commands in `AGENTS.md`.

## 6. OBC client and integration tests (design D10, D12; spec obc-server)

- [x] 6.1 Add `Obc/ObcClient` (endpoint from host and port or from `IServiceBrowser`; App Info on connect; server-to-client reader; message events with timestamps; 1 s retry after a drop or refusal, using `TimeProvider`) and `Obc/PressPairCounter`. Add unit tests for the counter (complete pairs, press while pressed, release without press) and for the client against the in-memory listener (App Info sent first, messages reported, retry after a drop). Verify the tests pass.
- [x] 6.2 Add the first integration tests over loopback, with the real `TcpObcListener`, the recording advertiser, the fake controller transport and `ObcClient`, covering:
  - Y and B messages;
  - A, Z and + sending nothing;
  - presses with no client dropped, and no burst on connect;
  - client replacement;
  - 100 rapid alternating B states giving 100 pairs and no anomalies;
  - App Info with and without shift buttons;
  - a server restart on the same port, after which the client reconnects;
  - the preferred port held by another socket.

  Link the shared `TestSupport` fakes into the project and remove its "ignore exit code 8" setting. Verify `dotnet test -c Release` passes twice in a row and the full coverage commands report `OpenBikeClick.Core` at 80 % or more.

## 7. Console tools (design D11)

- [x] 7.1 Add `tools/OpenBikeClick.ObcTestClient` with the arguments in D11, mDNS discovery through `DnsServiceBrowser`, printing of every message and of connects and disconnects, and a summary of pairs and anomalies per button on exit or Ctrl+C, plus a README with usage. Add it to `OpenBikeClick.slnx` under `/tools/`. Verify that `--help` prints usage, an argument error exits with 1, and it connects to a server started by an integration-style smoke run over loopback.
- [x] 7.2 Add `serve` to ClickProbe: it reuses the connect command's identify step and reconnect loop, runs `ObcServer` with `TcpObcListener`, `DnsServiceAdvertiser` and `ShiftForwarder`, prints server, client and shift events with latency or drop reason, and ends with the summary in D11. Update the ClickProbe README. Verify the build has 0 warnings and `serve` without an address prints usage and exits with 1.

## 8. Hardware and network check (developer steps)

- [x] 8.1 Developer step:
  1. Make sure the right-hand Click V2 is awake and not connected to anything else.
  2. Run `ClickProbe serve <right-unit address> --minutes 5`. If Windows Firewall asks, allow private networks.
  3. In a second terminal, run `ObcTestClient` with no arguments. It should discover "OpenBikeClick" by itself.
  4. Press Y, B, A, Z and + once each, about 2 s apart.
  5. Close the test client with Ctrl+C, start it again, and press Y and B once more.
  6. Stop `serve` with Ctrl+C, start it again, and check that the test client reconnects without help.

  Send back both terminals' output.
- [x] 8.2 Developer step:
  1. Run `ClickProbe serve <right-unit address> --minutes 10` and `ObcTestClient`.
  2. Press B 100 times at a normal pace (about 2 per second), in 10 groups of 10 with a short pause between groups.
  3. Stop the test client first, then `serve`.

  Send back both summaries. They are compared for AC-4 (controller-reported presses equal the pairs counted, with no anomalies) and AC-2 (p95 latency under 10 ms).
- [x] 8.3 Optional developer step (skipped by the developer on 11 December 2026; MyWhoosh is first tried in milestone 4):
  1. With `ClickProbe serve <right-unit address> --minutes 5` running, open MyWhoosh and look at its controller or OpenBikeControl settings, without accepting anything or riding.
  2. Report whether "OpenBikeClick" is listed. Send back the `serve` output, which shows any connection and the App Info MyWhoosh sends.
- [x] 8.4 Record the results of 8.1–8.3 in a "Verified" section of this change's `design.md`: discovery works, latency p50/p95/max, the AC-4 counts, and MyWhoosh's App Info if seen. Fix any bug found by hand with a regression test first. Verify `openspec validate obc-server --strict` passes.

## 9. Pull request

- [x] 9.1 Run `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`; verify every commit builds and passes
- [x] 9.2 Push the branch and open the PR titled `feat: add obc server and test client`; verify `build-test`, `commit-messages` and `pr-title` pass and the coverage summary shows `OpenBikeClick.Core` at 80 % or more

## Workflow follow-up

- Archive the change with `/opsx:archive` as the last commit of the PR (`docs(openspec): archive obc-server`), before it is merged; this creates `openspec/specs/obc-server/`; wait for all checks to pass.
- Developer step: merge the PR on GitHub with a merge commit, after the archive commit is in.
