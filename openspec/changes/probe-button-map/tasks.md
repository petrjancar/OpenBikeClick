## 1. ClickProbe mapping

- [x] 1.1 Add `--map BUTTON=ID` to `serve` in `ProbeArguments` (design D2): repeatable; BUTTON is `A`, `Z` or `Plus`, case-insensitive; ID is two hex digits with an optional `0x`. Mapping Y or B, an unknown name, a duplicate button, or a bad ID is an argument error. Update `Usage`. In `ServeMonitor`, forward mapped buttons on press and release through `ObcServer.SendButton` (D3). Print `-> sent 0x18 pressed in … ms` or `-> dropped 0x18 pressed: …` per event, and count the mapped IDs in the summary.
- [x] 1.2 Verify that the build has 0 warnings and all tests pass. Check `--help` and four argument errors (`--map Y=18`, `--map A=1FF`, `--map Q=18`, `--map A=18 --map A=19`): each exits with 1. Check that `--map` on `connect` is rejected.
- [x] 1.3 Document `--map` in the ClickProbe README `serve` section, with the test plan from task 2.1. Commit `chore(obc-server): map free click buttons in the probe`.
- [x] 1.4 Let `--map` take Y and B too (design D2, changed on 16 December 2026): a mapped Y or B sends only its mapped ID. Forward the events in `ServeMonitor` instead of through `ShiftForwarder` (D3). Update the usage, the README and the test plan. Verify that the build has 0 warnings, all tests pass, `--map Y=10 --map B=11` is accepted, and the argument errors other than `--map Y=18` still exit with 1. Commit `chore(obc-server): map the shift buttons in the probe too`.

## 2. Developer test in MyWhoosh

- [x] 2.1 Developer step. Close OpenBikeClick. Run `dotnet run --project tools/OpenBikeClick.ClickProbe -c Release -- serve <right-unit address> --fast-link` with each mapping below, and start a free ride in MyWhoosh. Wait for "OBC client connected" and the App Info line. Press each mapped button once, then hold it for 2 s, and note what MyWhoosh does:
  1. `--map A=18 --map Z=19 --map Plus=40`: on a plain road, at a junction where MyWhoosh shows turn arrows, and in a group if there is one.
  2. `--map Y=10 --map B=11 --map Z=12 --map A=13 --map Plus=14`: while riding, and in the pause or menu screen.
  3. `--map A=14 --map Z=15 --map Plus=16 --map Y=17`: while riding, in the pause or menu screen, and in an end-of-ride or workout dialog.

  Send back, for each ID and situation, what happened (or "nothing"), the MyWhoosh version from the Store, and the probe's summary.
- [x] 2.2 Add the "Findings" section to `design.md` from the developer's results (D4). Commit `docs(openspec): record mywhoosh button findings`.

## 3. Pull request

- [ ] 3.1 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Open the pull request `chore(obc-server): map click buttons in the probe`, and verify `build-test`, `commit-messages` and `pr-title` pass.

Outside the tracked tasks:

- Archive the change with `openspec archive probe-button-map --skip-specs` as the last commit of the pull request, after the developer's go-ahead.
