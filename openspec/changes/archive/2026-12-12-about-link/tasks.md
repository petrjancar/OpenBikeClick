# Tasks

## 0. Design record (design D4)

- [x] 0.1 Developer step: open [OpenBikeClick UI](https://claude.ai/artifact/MhLZWnygS3jHU4gG5vV36f) and check the six artboards, above all Settings with the link in About. Send back: "approved", or what to change.
- [x] 0.2 Add the current-design section to `docs/ui-design/README.md` with the canvas link and the approved version (from the artifact's history). Verify the link and the version are the ones the developer approved.

## 1. Repository link (design D1 to D3)

- [x] 1.1 Write the tests of D3 in `SettingsViewModelTests` (with `web <uri>` in the fake actions) and see them fail to build or fail.
- [x] 1.2 Add `IAppActions.OpenWebPage(Uri)`, `AppActions.OpenWebPage` with `Launcher.LaunchUriAsync`, and `RepositoryAddress` and `OpenRepositoryCommand` to `SettingsViewModel`. Verify the tests pass and `dotnet build -c Release` and `dotnet test -c Release` pass.
- [x] 1.3 Add the link to the About card in `SettingsPage.xaml` as in D2. Verify the build passes, and start the app once to see the link under the version line, lined up with the text.

## 2. Developer check

- [x] 2.1 Developer step: build and start the app (`dotnet run --project src/OpenBikeClick.App -c Release`), open Settings, and:
  1. click `github.com/petrjancar/OpenBikeClick` under About: the project page opens in your browser;
  2. press Tab until the link has the focus, then Enter: the page opens again.

  Send back: "ok", or what happened instead.

## 3. Record and close

- [x] 3.1 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.
- [x] 3.2 Open the pull request `feat(status-ui): link the repository from about`. Verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive about-link` as the last commit of the pull request (`docs(openspec): archive about-link`); it updates the "Settings page" requirement in `openspec/specs/status-ui/spec.md`.
- Developer step: merge the pull request.
