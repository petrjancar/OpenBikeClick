# Proposal

## Why

OpenBikeClick has a POC specification and an OpenSpec setup, but no repository, solution, CI or written working rules. Every milestone change (M1 Click reader onwards) needs these in place first: a public GitHub repo with an enforced merge flow, a .NET solution that builds and tests, and CI that fails on a broken test, a missed coverage gate or a malformed commit message. Doing this as its own change keeps the M1 hardware investigation small and focused.

## What Changes

- Create the public GitHub repository `petrjancar/OpenBikeClick` and make the initial commit on `main` (the one commit that does not go through a pull request).
- Add `LICENSE` (MIT, `Copyright (c) 2026 petrjancar`), a `README.md` stub and a `.gitignore` for .NET, Visual Studio and local Claude Code settings.
- Add reference documents converted from the original PDFs:
  - `docs/poc-spec.md`: the POC specification, with one recorded deviation: the 100 % coverage gate for protocol code is dropped; only the Core assembly gate (at least 80 % line coverage) applies.
  - `docs/git-workflow.md`: Conventional Commits and semi-linear history, adapted from GitLab terms to GitHub (pull requests, `#123` references, merge settings), with history diagrams as mermaid `gitGraph` blocks.
- Add agent instructions: `AGENTS.md` (the shared instructions for any coding agent) and `CLAUDE.md` (imports `AGENTS.md` for Claude Code).
- Fill `openspec/config.yaml` with the project context (constraints) and apply guidance (one Conventional Commit per task, scope = capability name).
- Create the .NET 10 solution skeleton: `OpenBikeClick.slnx`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, the `src/OpenBikeClick.Core` class library and the `tests/OpenBikeClick.Core.Tests` and `tests/OpenBikeClick.IntegrationTests` xUnit projects, all on a Windows-specific target framework.
- Add `.github/workflows/ci.yml` on `windows-latest`: build, unit and integration tests, coverage report, Core coverage gate (at least 80 % line coverage) and a Conventional Commits check of every commit in a pull request; a separate `pr-title.yml` checks the pull request title, which becomes the merge commit title.
- Configure `main` branch protection: pull requests only, merge commits only (no squash or rebase merges), branch must be up to date, CI required, merge commit message taken from the pull request title.

Out of scope: the release workflow and installer (FR-26 to FR-28), the WinUI app, the `tools/` console apps and any product behaviour. These come with their milestone changes.

## Capabilities

### New Capabilities

None. This change sets up tooling, documentation and repository rules only; no product behaviour is specified or changed. The change opts out of spec deltas (`skip_specs: true`) and is archived with `--skip-specs`.

### Modified Capabilities

None.

## Impact

- New public GitHub repository `petrjancar/OpenBikeClick` with branch protection on `main`.
- New files at the repo root, under `docs/`, `src/`, `tests/` and `.github/workflows/`; `openspec/config.yaml` gains context and rules.
- Dependencies (all MIT or Apache-2.0): xUnit v3, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, coverlet.collector and ReportGenerator (as a local dotnet tool). Commit and coverage checks are small PowerShell scripts with no further dependencies.
- Every later change follows the branch, pull request, rebase and merge-commit flow set up here.
