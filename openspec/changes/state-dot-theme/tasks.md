## 1. Fix

- [x] 1.1 Reproduce the fault with the temporary build of design D2: after the switch the dots keep the old theme's colour. Then replace `Ui.ToneBrush` with one style per tone (design D1) and verify that the same check passes in both directions, that every tone still has its colour, and that the build has 0 warnings and all tests pass. Commit `fix(status-ui): match the state dots to the theme`.

## 2. Check and pull request

- [ ] 2.1 Developer step. Start the built app with Windows apps in light mode, connect the Zwift Click V2 and MyWhoosh, and open the Status page. Switch Windows to dark mode (Settings, Personalization, Colors, "Choose your app mode") and back. Both dots should have the same green each time, lighter in dark mode. Send back "ok", or a screenshot of what looks wrong.
- [ ] 2.2 Check that every commit builds and passes the tests with `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Open the pull request `fix(status-ui): match the state dots to the theme`, and verify that `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive state-dot-theme` as the last commit of the pull request, after the developer's go-ahead.
- After the merge, the release pull request gets the new README screenshots.
