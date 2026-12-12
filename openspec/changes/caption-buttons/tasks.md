# Tasks

## 1. Title bar (design D1, D2)

- [x] 1.1 In `MainWindow.xaml.cs` set `AppWindow.TitleBar.PreferredTheme` from the content's `ActualTheme` and update it on `ActualThemeChanged`; set `PreferredHeightOption` to `Tall`. In `MainWindow.xaml` make the title bar row 48 px. Verify `dotnet build -c Release` and `dotnet test -c Release` pass, and start the app once in the current Windows mode to see the title bar with the icon and name centred.

## 2. Developer check (design D3)

- [x] 2.1 Developer step: check the title bar.
  1. Build and start the app: `dotnet run --project src/OpenBikeClick.App -c Release`.
  2. With Windows apps in dark mode, point at minimize, maximize and close in turn. The symbols should be light, the hover background dark grey (close: red), and each hover background should fill the title bar from top to bottom.
  3. Switch Windows to light mode (Settings, Personalization, Colors, "Choose your app mode") with the app open, and point at the buttons again.
  4. Make the window as small as it goes and look at the Status page.

  Send back: "ok", or a screenshot of what looks wrong.

## 3. Screenshots (design D4)

- [x] 3.1 Developer step: retake both pictures as in CONTRIBUTING.md, Screenshots: connect the Click V2 and MyWhoosh, shift a few times, open the Status page, then run `pwsh docs/images/make-screenshots.ps1 -Theme light` in light mode and `-Theme dark` in dark mode. Send back: "done".
- [x] 3.2 Show both pictures in `README.md` with a `<picture>` element, and ask for both again in CONTRIBUTING.md, Screenshots. Verify both picture paths exist, look at both pictures, and check that the README on the branch renders on GitHub.

## 4. Record and close

- [ ] 4.1 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.
- [ ] 4.2 Open the pull request `fix(status-ui): match the caption buttons to the theme`. Verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive caption-buttons` as the last commit of the pull request (`docs(openspec): archive caption-buttons`); it adds the requirement to `openspec/specs/status-ui/spec.md`.
- Developer step: merge the pull request.
