# Design

## Context

The folder `C:\Users\pjancar\source\OpenBikeClick` holds only `openspec/` (initialised, no specs) and `.claude/` (OpenSpec skills and commands). It is not a git repository, and `petrjancar/OpenBikeClick` does not exist on GitHub yet. Tooling on the developer PC: git, GitHub CLI 2.106.1 (logged in as `petrjancar`, scopes `repo` and `workflow`), .NET SDK 10.0.202.

The source documents are two PDFs on the developer's desktop: the POC specification and the git workflow. Both become Markdown files in the repo (see proposal.md).

## Goals / Non-Goals

**Goals:**
- After this change, a milestone change can start with `/opsx:propose` and finish with a merged pull request without any further setup.
- The rules in `docs/git-workflow.md` are enforced by GitHub and CI where that is possible, and written down where it is not.
- No dependency beyond what the POC spec already names, plus nothing that needs a licence check.

**Non-Goals:**
- No product code. `OpenBikeClick.Core` stays empty until M1.
- No release automation, versioning tools or changelog generation.
- No local git hooks. Checks run in CI; the local per-commit build check is a documented command.

## Decisions

### D1. Order of work: one direct commit, then everything through a pull request

`main` has to exist before a pull request can target it. The first commit goes straight to `main` and holds only documents and planning:

```
initial commit on main            LICENSE, README.md, .gitignore, AGENTS.md, CLAUDE.md,
                                  docs/, openspec/ (including this change), .claude/
branch ci/bootstrap-repo  -> PR   openspec/config.yaml, solution skeleton, CI workflows,
                                  check scripts, then the archive commit last
```

The repo is created and pushed with `gh repo create petrjancar/OpenBikeClick --public --source . --remote origin --push`. Branch protection is applied while the bootstrap PR is open and before it is merged, so the bootstrap merge itself goes through the rules.

Alternative: put everything in the initial commit. Rejected, because CI and the merge rules would then never have been exercised by a real pull request.

### D2. Solution file: `OpenBikeClick.slnx`

The .NET 10 SDK creates the XML-based `.slnx` format by default. It is shorter, readable and merges cleanly. Visual Studio 2022 (17.13+) and Visual Studio 2026 open it. The POC spec's layout names `OpenBikeClick.sln`; that layout was a suggestion and this is the only difference.

Alternative: classic `.sln` with `--format sln`. Kept as fallback if a tool needed later (WinUI tooling in M4) cannot read `.slnx`.

### D3. Target framework: `net10.0-windows10.0.26100.0`, Windows 11 minimum

Core needs the WinRT Bluetooth APIs in M1, so it uses a Windows-specific target framework from the start; the test projects use the same one. `SupportedOSPlatformVersion` is `10.0.22000.0` (Windows 11). The WinRT projections come from NuGet, so the build does not depend on a Windows SDK installed on the runner.

### D4. Shared build settings

- `global.json` pins SDK `10.0.202` with `rollForward: latestFeature`, so the CI runner and the developer PC use the same feature band.
- `Directory.Build.props`: `Nullable` enabled, `ImplicitUsings` enabled, `TreatWarningsAsErrors` true, `LangVersion` latest, `ContinuousIntegrationBuild` true when `CI` is set.
- `Directory.Packages.props`: central package management, so every version is in one file.
- `.editorconfig`: standard .NET conventions, CRLF not enforced (`.gitattributes` sets `* text=auto`).

### D5. Tests and coverage gate

- xUnit v3 for both test projects, run by `dotnet test` on the Microsoft Testing Platform (`"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`). The .NET 10 SDK refuses the VSTest mode for xUnit v3 4.x, so the VSTest adapter (`xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`) is not used.
- The test projects start without tests; no placeholder tests are added. CI must pass in that state: zero tests is not an error, and a missing coverage report counts as zero coverable lines. On the testing platform an empty test project exits with code 8; `tests/Directory.Build.props` passes `--ignore-exit-code 8` until both projects have tests, and M1 removes it.
- Coverage is collected with `coverlet.MTP` (MIT), coverlet's extension for the testing platform: `dotnet test --coverlet --coverlet-output-format cobertura --results-directory TestResults`, one Cobertura file per test project. Microsoft's own code coverage extension was not chosen because it is not under an MIT-compatible licence.
- `tests/Directory.Build.props` also adds `using Xunit;` globally to both test projects.
- ReportGenerator, installed as a local dotnet tool (`.config/dotnet-tools.json`), merges the reports into an HTML report (CI artifact), a Markdown summary (job summary) and `Summary.json`.
- `.github/scripts/check-coverage.ps1` reads `Summary.json` and fails the job if the `OpenBikeClick.Core` assembly is below 80 % line coverage. The gate is per assembly only, as decided; the POC spec's 100 % protocol gate is dropped and recorded as a deviation in `docs/poc-spec.md`.
- If Core has no coverable lines (the state after this change), the script passes and writes a warning annotation. The gate becomes effective with the first code in M1, without anything invented to measure now.

Alternative: `coverlet.msbuild` with its built-in `Threshold`. Rejected: it gates each test project on its own, so unit and integration coverage of Core cannot be combined, and its support for xUnit v3 test executables is less certain.

### D6. Commit message and PR title checks: a PowerShell script, no Node packages

`.github/scripts/check-commits.ps1` runs on `pull_request` events. For every commit in `base..head` it checks:

- header matches `type(scope)!: description` with `type` one of `feat`, `fix`, `refactor`, `docs`, `test`, `ci`, `chore`, `revert`; scope lowercase kebab-case and optional; `!` optional;
- description starts with a lowercase letter and does not end with a period;
- header is at most 72 characters;
- the commit is not a merge commit (a branch must be rebased onto `main`, not have `main` merged into it).

The same script, called with the PR title, checks the title against the same pattern with a limit of 64 characters, because GitHub appends ` (#123)` when it uses the title as the merge commit title.

The imperative mood cannot be checked by a pattern; it stays a review rule.

Alternative: commitlint with `@commitlint/config-conventional`. Rejected: it needs a `package.json` and Node packages in a .NET repo, its default types (`build`, `perf`, `style`) differ from the workflow's list and must be overridden anyway, and it does not reject merge commits.

### D7. Workflows

- `.github/workflows/ci.yml`, on push to `main` and on `pull_request` (opened, synchronize, reopened):
  - job `build-test` on `windows-latest`: checkout, setup-dotnet from `global.json`, restore, build `Release`, test with coverage, ReportGenerator, coverage gate, upload report artifact, write job summary;
  - job `commit-messages` on `ubuntu-latest` (PowerShell is preinstalled), PR events only: checkout with full history, run `check-commits.ps1`.
- `.github/workflows/pr-title.yml`, on `pull_request` (opened, edited, synchronize, reopened): job `pr-title` on `ubuntu-latest` runs the title check. It is separate so that editing a PR title does not rebuild and cannot overwrite a failed build result.
- Both workflows run with `permissions: contents: read`. Actions are pinned to their current major versions (`actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/upload-artifact@v7`); `windows-latest` is used as the POC spec says. The PR title and commit SHAs reach the scripts through environment variables, never interpolated into the script text, so a crafted PR title cannot inject commands.

### D8. Repository settings and branch protection (GitHub, free plan, public repo)

Repository settings (`gh repo edit` and `gh api -X PATCH repos/petrjancar/OpenBikeClick`):
- merge commits allowed; squash merge and rebase merge disabled;
- merge commit title = PR title, merge commit message = PR body;
- "Always suggest updating pull request branches" on; head branches deleted automatically after merge.

Branch protection on `main` (`gh api -X PUT repos/petrjancar/OpenBikeClick/branches/main/protection`):
- pull request required, 0 approvals (single developer; the author cannot approve their own PR);
- required status checks `build-test`, `commit-messages`, `pr-title`, with "branch must be up to date" (strict);
- rules apply to administrators too, so the owner cannot push to `main` directly;
- force pushes and deletion of `main` blocked;
- "require linear history" off, because it would forbid merge commits.

GitHub's "Update branch" button merges `main` into the branch by default. The workflow doc tells the developer to use its "Update with rebase" option or to rebase locally; if a merge commit slips in anyway, `commit-messages` fails.

### D9. AGENTS.md is the single source; CLAUDE.md imports it

`AGENTS.md` is read by most coding agents (Codex, Cursor, Copilot and others). Claude Code reads `CLAUDE.md` and supports imports, so `CLAUDE.md` contains `@AGENTS.md` and only notes that apply to Claude Code alone. This avoids two copies that drift apart.

`AGENTS.md` stays short and links to the docs instead of repeating them. Outline:
- what the project is, in two sentences, with links to `docs/poc-spec.md` and `docs/git-workflow.md`;
- hard rules: MIT-compatible dependencies only; BikeControl, swift-click and ajchellew/zwiftplay may be read but never copied; one purpose; no UI dependencies in Core; hardware and OS behind interfaces, time through `TimeProvider`;
- repo layout and build, test and coverage commands;
- OpenSpec workflow: one change per milestone or feature, `/opsx:propose`, `/opsx:apply`, archive as the last commit of the change's PR, `--skip-specs` only for tooling or docs changes;
- git workflow in brief: branch `type/change-name`, one Conventional Commit per task, rebase before merging, `git push --force-with-lease` only, run `git rebase --exec "dotnet test" main` before merging;
- stop points: the agent cannot use the Click V2 or MyWhoosh; at each milestone it stops and tells the developer exactly what to do and what to send back.

### D10. openspec/config.yaml

- `context`: Windows 11 x64 desktop app in C# on .NET 10 with WinUI 3 (unpackaged); MIT licence and MIT-compatible dependencies only; reference projects may be read, not copied; `docs/poc-spec.md` is the reference for requirements; specs grow through milestone changes.
- `rules.specs`: scenarios use the acceptance criteria and test scenarios of `docs/poc-spec.md` where they apply; requirement IDs (FR-n, AC-n) are kept in the requirement text for traceability.
- `rules.tasks`: tests are tasks of the same change; steps that need the developer's hardware or MyWhoosh are marked as developer steps; the last task is archiving the change as the last commit of its PR.
- `operations.apply.guidance`: work on branch `type/<change-name>`; one Conventional Commit per task or tightly related task group, scope = capability name (or `ci`, `deps`, `docs`, `openspec`); every commit builds and passes tests.

### D11. Converting the PDFs

- `docs/poc-spec.md` keeps the text, tables and FR and AC numbering of the PDF. The architecture figure becomes a mermaid flowchart. A "Deviations" section at the top lists decisions that differ from the PDF: the protocol coverage gate is dropped. The spec's own OpenSpec step "seed `openspec/specs/` from this document" is replaced by "specs grow through milestone changes".
- `docs/git-workflow.md` keeps the structure of the PDF and replaces GitLab terms: merge request becomes pull request, `(!123)` becomes `(#123)`, GitLab merge trains are dropped, and a section "How this repo enforces it" lists D6 to D8. The three history figures become mermaid `gitGraph` blocks.

### D12. What is committed from `.claude/`

`.claude/skills/` and `.claude/commands/` (OpenSpec tooling) are committed, so the `/opsx:*` commands work for anyone who clones the repo. `.claude/settings.local.json` is ignored.

## Risks / Trade-offs

- [The repo is public from the first push; anything in the initial commit is published at once] → The initial commit is shown to the developer for review, and the push happens only after explicit approval.
- [Ignoring exit code 8 hides a test project whose tests all disappear] → Temporary: M1 removes the setting once both projects have tests; until then the coverage gate catches lost tests as soon as Core has code.
- [Admin rules on `main` block the owner from a quick direct fix] → Accepted; every fix goes through a PR. The owner can lift the protection temporarily in the repo settings in an emergency.
- [`windows-latest` moves to a new image] → `global.json` and NuGet-based projections keep the build independent of preinstalled SDKs; a broken image shows up as a red CI run, not a silent change.
- [The required checks do not exist until they have run once] → Branch protection is applied while the bootstrap PR is open, after its first CI run, so the check names are known to GitHub.
- [The `.slnx` format is not read by a tool needed later] → Create a classic `.sln` with `dotnet new sln --format sln` and add the projects again; it takes a minute.

## Migration Plan

Not applicable: nothing exists yet. To undo the change, delete the GitHub repository and the local `.git` folder.
