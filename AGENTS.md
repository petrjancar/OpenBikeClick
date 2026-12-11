# Agent instructions

OpenBikeClick is a Windows 11 desktop app (C#, .NET 10, WinUI 3) that reads a Zwift Click V2 controller over Bluetooth LE and sends shift up and shift down to MyWhoosh through the OpenBikeControl protocol. It is a proof of concept with one purpose: turn Click presses into shifts.

- Requirements, scope and milestones: [docs/poc-spec.md](docs/poc-spec.md). Its Deviations section overrides the text below it.
- Commits, branches and merging: [docs/git-workflow.md](docs/git-workflow.md).

## Hard rules

- **Licences.** The project is MIT. Every dependency must be MIT, BSD or Apache-2.0. There are two exceptions, both in the [Deviations](docs/poc-spec.md#deviations) of the spec: the Microsoft platform SDKs the spec requires (the Windows SDK projections and the Windows App SDK with the packages it pulls in), used under their own redistributable terms (D-6), and Inno Setup, used only to build the installer (D-7). BikeControl, swift-click and ajchellew/zwiftplay may be read to understand the protocol, but never copied, translated or closely paraphrased into this repo. Code from MIT sources may be reused with attribution.
- **One purpose.** Do not add features outside [docs/poc-spec.md](docs/poc-spec.md). If a task seems to need one, stop and ask.
- **Core has no UI.** `src/OpenBikeClick.Core` holds BLE, protocol and OBC server code and references no UI framework.
- **Testable by design.** Hardware and the OS sit behind interfaces with thin adapters (BLE transport, mDNS, TCP listener, power events, settings store). Time comes from `TimeProvider`. Protocol code is pure functions from bytes to values and back. Connection logic is explicit state machines.
- **Tests come with the change.** Tests are tasks of the same OpenSpec change, never a follow-up. A bug found by hand gets a regression test before the fix.

## Repository layout

```
docs/                   poc-spec.md, git-workflow.md
openspec/               specs/ (what is built), changes/ (planned and archived work)
src/                    OpenBikeClick.Core (core library), OpenBikeClick.Presentation (view models),
                        OpenBikeClick.App (WinUI 3 app)
tests/                  OpenBikeClick.Core.Tests and OpenBikeClick.Presentation.Tests (unit),
                        OpenBikeClick.IntegrationTests
tools/                  OpenBikeClick.ClickProbe, OpenBikeClick.ObcTestClient (console tools)
installer/              Inno Setup script; scripts that build and check the installer
.github/workflows/      ci.yml, pr-title.yml, release.yml
.github/scripts/        check-coverage.ps1, check-commits.ps1, get-version.ps1,
                        test-get-version.ps1
```

## Build, test and coverage

Run from the repository root (PowerShell 7):

```powershell
dotnet build -c Release
dotnet test -c Release
```

Coverage, as CI measures it (gate: at least 80 % line coverage of the `OpenBikeClick.Core` assembly):

```powershell
Remove-Item TestResults, coverage -Recurse -Force -ErrorAction SilentlyContinue
dotnet test -c Release --coverlet --coverlet-output-format cobertura --results-directory TestResults
dotnet tool restore
dotnet reportgenerator -reports:"TestResults/**/*.cobertura*.xml" -targetdir:coverage -reporttypes:"Html;JsonSummary;MarkdownSummaryGithub"
pwsh .github/scripts/check-coverage.ps1 -SummaryPath coverage/Summary.json
```

The first line removes reports from earlier runs, which would otherwise be merged into the result. The HTML report is `coverage/index.html`.

Tests run on the Microsoft Testing Platform (set in `global.json`) with xUnit v3 and coverlet. The build treats warnings as errors.

Check a commit header or a pull request title before pushing:

```powershell
pwsh .github/scripts/check-commits.ps1 -Header "feat(obc-server): add tcp server"
pwsh .github/scripts/check-commits.ps1 -Base origin/main -Head HEAD
```

## OpenSpec workflow

- Every milestone and every later feature is one OpenSpec change: `/opsx:propose <name>`, developer review, `/opsx:apply`, then `/opsx:archive`.
- `openspec/specs/` describes what is built. It grows when a change is archived; do not write requirements there directly.
- Archiving is the last commit of the change's pull request. Tooling or docs-only changes set `skip_specs: true` and are archived with `--skip-specs`.

## Git workflow in brief

- Branch `type/<change-name>`, for example `feat/click-reader`; one branch and one pull request per change.
- One Conventional Commit per task or tightly related group of tasks: `type(scope): description`, lowercase, imperative, no period, header at most 72 characters. The scope is the capability name, or `ci`, `deps`, `docs` or `openspec`.
- The pull request title is a Conventional Commits header of at most 64 characters; it becomes the merge commit title.
- Rebase onto `main`, never merge `main` into the branch. Force push only with `git push --force-with-lease`.
- Before merging, check that every commit builds and passes:
  `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`
- Never merge a pull request yourself; the developer merges.

## Stop points

You cannot operate the Zwift Click V2, Bluetooth hardware or MyWhoosh. When a task needs them, stop and tell the developer exactly what to do and what to send back (logs, raw BLE dumps, test client output). Also ask before creating a version tag or a GitHub release; push only to feature branches, never to `main`.
