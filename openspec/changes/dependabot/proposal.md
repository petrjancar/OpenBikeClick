# Proposal

## Why

Nothing tells the developer when a dependency has a new version: the NuGet packages, the .NET SDK that builds the self-contained app (and so decides which .NET runtime ships in the installer), the local reportgenerator tool and the GitHub Actions. A fix in any of them reaches riders only if someone notices it and makes a release. WinParted, by the same author, gets a few grouped Dependabot pull requests a month for this.

## What Changes

- **`.github/dependabot.yml`**, modelled on WinParted's: monthly, grouped updates for NuGet (including the local tools in `.config/dotnet-tools.json`), the .NET SDK in `global.json`, and GitHub Actions. Commits and pull requests are titled `chore(deps): …`.
- **Commit checks accept Dependabot's long titles.** Dependabot's titles follow the commit rules except length: a group with one update is titled like `chore(deps): bump Microsoft.Extensions.TimeProvider.Testing from 11.1.0 to 11.2.0 in the test group`, longer than 72 characters. `check-commits.ps1` skips only the length rule for commits authored by Dependabot and for pull requests it opened; every other rule stays.
- **A test for `check-commits.ps1`**, run by CI like the version script's test, covering the existing rules and the new exception.
- **Docs:** how to handle a Dependabot pull request (CONTRIBUTING.md) and the length exception (`docs/git-workflow.md`).

## Capabilities

### New Capabilities

None. This is repository tooling and docs, so the change sets `skip_specs: true`.

### Modified Capabilities

None.

## Impact

- New: `.github/dependabot.yml`, `.github/scripts/test-check-commits.ps1`.
- Changed: `.github/scripts/check-commits.ps1`, `.github/workflows/ci.yml` (runs the new test), `.github/workflows/pr-title.yml` (passes the pull request's author), `CONTRIBUTING.md`, `docs/git-workflow.md`, `AGENTS.md` (script list).
- No change to the app or its tests. Dependabot starts opening pull requests once the file is on `main`.
