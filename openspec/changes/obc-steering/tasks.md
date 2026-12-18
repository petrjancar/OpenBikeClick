## 1. Design

- [x] 1.1 Add two steering rows to the sample log of the Status page on the design canvas, and the steering warning alone and with the shifting warning (design D3, D6), and get the developer's approval. Record the approved version in `docs/ui-design/README.md`. Commit `docs(status-ui): record the approved steering design`.

## 2. Steering

- [x] 2.1 Rename the types of design D4, with no change of behaviour. Verify that the build has 0 warnings and that all tests pass unchanged apart from the names. Commit `refactor(button-input): name button actions beyond shifting`.
- [x] 2.2 Write the tests first (design D1, D2, D5): Z maps to steer left and A to steer right, and + to no action; the forwarder sends `0x18` and `0x19` on press and on release; a held Z gives one press and one release; a press of A without a client is dropped with "Dropped: MyWhoosh not connected"; the log shows "Z pressed → steer left" and "A released → steer right" with "Sent" and the latency; an integration test in which the test client receives `01 18 01`, `01 18 00`, `01 19 01` and `01 19 00`. Verify the new tests fail without the change. Then add the steering IDs to `ObcButtons`, the assignment, the forwarder and the log, and verify the tests pass. Commit `feat(button-input): steer with z and a`.
- [x] 2.3 Write the tests first (design D3): App Info without `0x18` or `0x19` raises "MyWhoosh did not report steering support" and logs "App Info without steering buttons" with the button IDs; App Info with both, without App Info, or with a count of 0 raises no steering warning; the Status page shows the steering message bar with "Steering is still sent.", and the card in the caution tone with "Reported buttons do not include steer left or steer right"; with both missing, both bars in the order shifting, steering, and the card line "Reported buttons do not include shifting or steering"; the bar and the card state go away when the client disconnects. Verify the new tests fail without the change, then implement it and verify they pass. Commit `feat(obc-server): warn when mywhoosh does not report steering`.
- [x] 2.4 Name `0x18` and `0x19` in the output of the test client and the probe, and list them in the test client's default App Info so that it raises no steering warning. Commit `chore(obc-server): name steering in the test client`.
- [x] 2.5 Describe steering in README.md (what the buttons do, the steering warning, the known limits), in AGENTS.md (the one-line description), and in the probe's README, whose example "A pressed -> no action" no longer holds. Commit `docs: describe steering`.

## 3. Check and pull request

- [ ] 3.1 Developer step. Close OpenBikeClick if it runs, start the built app, connect the controller and MyWhoosh, and start a free ride. Then:
  1. press Z, then A: the rider steers left, then right;
  2. hold Z for about 3 seconds: the rider keeps steering left until you let go;
  3. press Y and B: shifting still works;
  4. press +: nothing happens, and the log shows "Plus pressed" with "No action";
  5. check the log: "Z pressed → steer left" and the others with "Sent" and a latency.

  Send back "ok", or what differs.
- [ ] 3.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and that the coverage gate passes. Open the pull request `feat(button-input): steer with z and a`, and verify `build-test`, `commit-messages` and `pr-title` pass.

Outside the tracked tasks:

- Archive the change with `openspec archive obc-steering` as the last commit of the pull request, after the developer's go-ahead.
