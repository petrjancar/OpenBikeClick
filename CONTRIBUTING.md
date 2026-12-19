# Contributing to OpenBikeClick

## Prerequisites

- Windows 11 (x64) with Bluetooth LE, to run the app against a real controller.
- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` asks for 10.0.202 or a later feature band.
- PowerShell 7 for the scripts.
- To build the installer: [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 or newer (`winget install JRSoftware.InnoSetup`).
- Optional: Visual Studio 2026 with the "WinUI application development" workload, for working on the UI.

## Build, run and test

From the repository root:

```powershell
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/OpenBikeClick.App -c Release
```

The build treats warnings as errors. Tests run on the Microsoft Testing Platform (set in `global.json`) with xUnit v3. `tests/OpenBikeClick.IntegrationTests` use real loopback sockets but no Bluetooth hardware.

A local build shows the version from `src/OpenBikeClick.App/OpenBikeClick.App.csproj` with `-dev`, for example `0.7.0-dev`.

### Coverage

CI requires at least 80 % line coverage of the `OpenBikeClick.Core` assembly. To measure it as CI does:

```powershell
Remove-Item TestResults, coverage -Recurse -Force -ErrorAction SilentlyContinue
dotnet test -c Release --coverlet --coverlet-output-format cobertura --results-directory TestResults
dotnet tool restore
dotnet reportgenerator -reports:"TestResults/**/*.cobertura*.xml" -targetdir:coverage -reporttypes:"Html;JsonSummary;MarkdownSummaryGithub"
pwsh .github/scripts/check-coverage.ps1 -SummaryPath coverage/Summary.json
```

The first line removes reports from earlier runs, which would otherwise be merged into the result. The HTML report is `coverage/index.html`.

## Installer

```powershell
pwsh installer/build-installer.ps1 -Version 1.2.3
```

This publishes the self-contained app, collects the licence texts of every package it ships and writes `artifacts/OpenBikeClick-1.2.3-setup.exe`. A shipped package with an unknown licence fails the build. The version may also be a pre-release, such as `1.2.3-dev.7`.

`installer/test-installer.ps1` installs, reinstalls and uninstalls the installer silently and checks the result. It removes the app and its settings, so it refuses to run for a Windows user who has OpenBikeClick installed or has used it; CI runs it on every pull request.

## Releasing

The version of the next release is `<VersionPrefix>` in `src/OpenBikeClick.App/OpenBikeClick.App.csproj`. Pushing the tag `v<version>` on `main` builds, tests and publishes a GitHub Release with the installer. The developer chooses the version and approves each tag. A tag `v<version>-beta.N` publishes a pre-release, which the app announces only to riders who include pre-releases. The full steps, and what to do when a release fails, are in [docs/git-workflow.md, Releasing](docs/git-workflow.md#releasing).

To see the update notice without a newer release, start the app with an older version to compare with: `dotnet run --project src/OpenBikeClick.App -c Release -- --pretend-version 0.3.0`. It makes one real request to GitHub.

## Dependency updates

[Dependabot](.github/dependabot.yml) opens pull requests once a month, grouped: `windows-app-sdk` (the Windows App SDK and CsWin32), `test`, `other` (the remaining NuGet packages and the reportgenerator tool), the .NET SDK in `global.json`, and `actions`. Their titles start with `chore(deps):`, and they may be longer than the usual limit (see [docs/git-workflow.md](docs/git-workflow.md#ci-checks)).

Before merging one:

- All checks must pass. A new SDK or analyzer can turn up warnings, which fail the build here; fix them in a separate pull request, or close the update and wait for the next one.
- For the `windows-app-sdk` group, also run the app and look at the Status, Devices, Buttons and Settings pages: CI builds the UI but does not look at it.
- If a package shipped in the installer changes its licence, the installer build fails. The update then waits until the licence is checked against the rules in [AGENTS.md](AGENTS.md).
- When the branch is out of date with `main`, comment `@dependabot rebase` on the pull request instead of using "Update branch", so that the history stays without merge commits and Dependabot keeps maintaining it.

The .NET SDK updates stay within the current major version: Dependabot ignores a new major .NET. Moving to one changes the runtime the installer ships, so it is its own OpenSpec change.

An update reaches riders only with the next release.

## Screenshots

The README shows the Status page in the reader's theme, light or dark, taken by `docs/images/make-screenshots.ps1` from the running app. Retake both pictures when the window changes:

1. Start OpenBikeClick, connect the right-hand Click V2 and MyWhoosh, shift a few times, and open the Status page.
2. With Windows in light mode: `pwsh docs/images/make-screenshots.ps1 -Theme light`
3. With Windows in dark mode: `pwsh docs/images/make-screenshots.ps1 -Theme dark`

Check both pictures before committing them: they show the controller's Bluetooth address, and may show the network address of MyWhoosh's PC.

## Developer tools

- [ClickProbe](tools/OpenBikeClick.ClickProbe/README.md) inspects a Zwift Click V2 over Bluetooth LE and records captures that become test fixtures.
- [ObcTestClient](tools/OpenBikeClick.ObcTestClient/README.md) stands in for MyWhoosh, so the OpenBikeControl server can be tested without it.
- `tools/make-app-icon.cs` makes the app icon.

## Project layout

| Path | Contents |
|---|---|
| `src/OpenBikeClick.Core` | Bluetooth LE, the Click protocol, the OpenBikeControl server, settings and logging; no UI |
| `src/OpenBikeClick.Presentation` | View models |
| `src/OpenBikeClick.App` | WinUI 3 app |
| `tests/` | Unit tests of Core and Presentation, and integration tests |
| `tools/` | ClickProbe, ObcTestClient and the icon script |
| `installer/` | Inno Setup script and the scripts that build and check the installer |
| `.github/` | CI, pull request title check and release workflows with their scripts, and the Dependabot configuration |
| `openspec/` | Specifications of what is built (`specs/`) and planned or archived changes (`changes/`) |
| `docs/` | The POC specification, the git workflow, the approved UI design and the README screenshots |

## How work is planned

Every feature or fix starts as an [OpenSpec](https://github.com/Fission-AI/OpenSpec) change in `openspec/changes/`: a proposal, the spec changes, a design and tasks, reviewed by the developer before any code is written. Tests are tasks of the same change. Archiving the change, the last commit of its pull request, merges its specs into `openspec/specs/`.

Commits follow Conventional Commits, and pull requests are rebased onto `main` and merged with a merge commit; see [docs/git-workflow.md](docs/git-workflow.md).

The project is MIT. Every dependency must be MIT, BSD or Apache-2.0, apart from the exceptions listed in the [Deviations](docs/poc-spec.md#deviations) of the POC specification.

## Documents

- [docs/poc-spec.md](docs/poc-spec.md): the POC specification, completed with v0.4.0, and its deviations
- [docs/git-workflow.md](docs/git-workflow.md): commits, branches, merging, CI checks and releasing
- [docs/ui-design/README.md](docs/ui-design/README.md): the approved UI design
- [AGENTS.md](AGENTS.md): rules for coding agents working in this repository
