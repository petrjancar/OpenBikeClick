# Tasks

## 1. Documents and initial commit on main (design D1, D9, D11, D12)

- [x] 1.1 Run `git init -b main`; add `.gitignore` (from `dotnet new gitignore`, plus `.claude/settings.local.json`, `TestResults/` and `coverage/`) and `.gitattributes` (`* text=auto`); verify `git status --ignored` lists no `bin/`, `obj/` or `settings.local.json` as untracked
- [x] 1.2 Add `LICENSE` (MIT, `Copyright (c) 2026 petrjancar`) and a `README.md` stub (what the app does, POC status, links to `docs/` and the licence); verify the LICENSE text matches the standard MIT text word for word apart from the copyright line
- [x] 1.3 Convert the POC specification PDF into `docs/poc-spec.md` as described in D11, including the "Deviations" section and the architecture figure as a mermaid flowchart; verify FR-1 to FR-28, AC-1 to AC-7 and test scenarios 1 to 12 are all present and numbered as in the PDF
- [x] 1.4 Convert the git workflow PDF into `docs/git-workflow.md` as described in D11; verify it has no GitLab references (`!123`, merge request, merge trains), has three mermaid `gitGraph` blocks and has the "How this repo enforces it" section
- [x] 1.5 Write `AGENTS.md` following the outline in D9 and `CLAUDE.md` containing `@AGENTS.md`; verify every relative link in both files and in `README.md` points to an existing file
- [x] 1.6 Developer step: stage the files and show the developer the staged list and the documents; the push in 2.1 publishes them, so wait for explicit approval before continuing
- [x] 1.7 Commit on `main` as `docs: add project documents and openspec setup`; verify `git log` shows one commit and its header passes the pattern from D6

## 2. GitHub repository (design D1, D8)

- [x] 2.1 Create and push the public repository with `gh repo create petrjancar/OpenBikeClick --public --source . --remote origin --push`; verify `gh repo view petrjancar/OpenBikeClick --json visibility,defaultBranchRef` shows `PUBLIC` and `main`
- [x] 2.2 Apply the repository settings from D8 (merge commits only, merge commit title from PR title and message from PR body, branch update suggestions on, head branches deleted after merge); verify with `gh api repos/petrjancar/OpenBikeClick` that `allow_squash_merge` and `allow_rebase_merge` are false and `merge_commit_title` is `PR_TITLE`

## 3. Solution skeleton (design D2, D3, D4, D5)

- [x] 3.1 Create branch `ci/bootstrap-repo`; add `global.json`, `Directory.Build.props`, `Directory.Packages.props` and `.editorconfig` as described in D4; verify `dotnet --version` in the repo folder prints a 10.0 SDK
- [x] 3.2 Create `OpenBikeClick.slnx` with `src/OpenBikeClick.Core`, `tests/OpenBikeClick.Core.Tests` and `tests/OpenBikeClick.IntegrationTests` on `net10.0-windows10.0.26100.0` (D3), test projects with xUnit v3, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` and `coverlet.collector`; verify `dotnet build -c Release` succeeds with 0 warnings and `dotnet test -c Release` exits with 0
- [x] 3.3 Add ReportGenerator as a local dotnet tool in `.config/dotnet-tools.json`; verify `dotnet tool restore` succeeds and `dotnet reportgenerator -help` runs
- [x] 3.4 Write `.github/scripts/check-coverage.ps1` as described in D5; verify by running it against hand-made `Summary.json` inputs: Core at 85 % passes, Core at 75 % fails, no coverable lines passes with a warning, missing file passes with a warning
- [x] 3.5 Run the full local coverage pipeline (`dotnet test` with coverage, ReportGenerator, `check-coverage.ps1`); verify it exits with 0 and prints the "no coverable lines" warning; commit as `chore: add solution skeleton and coverage gate`

## 4. Commit message and PR title checks (design D6)

- [ ] 4.1 Write `.github/scripts/check-commits.ps1` with a commit-range mode and a PR-title mode as described in D6; verify against a list of headers: accepts `feat(obc-server): add tcp server`, `fix: handle empty list`, `ci!: drop node`, `revert: feat(auth): add single sign-on`; rejects `Feat: add x`, `feat: Add x`, `feat: add x.`, `wip`, a 73-character header, a 65-character title in title mode, and a merge commit in a test range; commit as `ci: add commit message and pr title checks`

## 5. OpenSpec configuration and agent instructions (design D9, D10)

- [ ] 5.1 Fill `openspec/config.yaml` with `context`, `rules.specs`, `rules.tasks` and `operations.apply.guidance` as described in D10; verify `openspec status --change bootstrap-repo --json` runs without errors and `openspec instructions tasks --change bootstrap-repo --json` includes the new context and rules
- [ ] 5.2 Run every build, test and coverage command written in `AGENTS.md` exactly as written and fix any that fail; commit as `chore(openspec): add project context and apply guidance` (plus `docs: ...` for any AGENTS.md fix)

## 6. CI workflows and branch protection (design D7, D8)

- [ ] 6.1 Add `.github/workflows/ci.yml` (jobs `build-test` and `commit-messages`) and `.github/workflows/pr-title.yml` (job `pr-title`) as described in D7; commit as `ci: add build, test and coverage workflow`
- [ ] 6.2 Run `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" main`; verify every commit on the branch builds and passes
- [ ] 6.3 Push the branch and open the PR titled `ci: bootstrap repository and ci`; verify `build-test`, `commit-messages` and `pr-title` pass, the coverage report artifact is uploaded and the job summary shows the coverage table
- [ ] 6.4 Push a temporary commit with the header `WIP`; verify `commit-messages` fails; remove it with a rebase and `git push --force-with-lease`; verify all checks pass again
- [ ] 6.5 Apply branch protection on `main` as described in D8; verify with `gh api repos/petrjancar/OpenBikeClick/branches/main/protection` that the three checks are required with `strict: true`, admins are included, force pushes are blocked and linear history is not required
- [ ] 6.6 Verify in the PR page that the only merge option offered is "Create a merge commit" and that the PR shows as ready to merge

## Workflow follow-up

- Archive the change with `openspec archive bootstrap-repo --skip-specs` as the last commit of the PR (`docs(openspec): archive bootstrap-repo`), push it and wait for all checks to pass.
- Developer step: merge the PR on GitHub with a merge commit.
- Verify `git log --first-parent main` after `git pull` shows `ci: bootstrap repository and ci (#1)` on top of the initial commit, and that the remote branch was deleted; delete the local branch.
