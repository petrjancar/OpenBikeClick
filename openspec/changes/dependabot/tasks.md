# Tasks

## 1. Test the commit checks (design D3)

- [x] 1.1 Add `.github/scripts/test-check-commits.ps1` with the cases of D3 that hold today (everything except the Dependabot exception), and run it in `build-test` in `ci.yml` after "Test the version script". Verify it passes locally, and that it fails when one expected exit code in it is changed.

## 2. Length exception for Dependabot (design D2)

- [x] 2.1 Write the Dependabot test cases of D3 first and see them fail. Then add the exception to `check-commits.ps1` (author email in range mode, `-Author` in title mode, updated help text) and pass `github.event.pull_request.user.login` to it in `pr-title.yml` through an environment variable. Verify the test passes and `pwsh .github/scripts/check-commits.ps1 -Base origin/main -Head HEAD` still passes on the branch.

## 3. Dependabot (design D1)

- [x] 3.1 Add `.github/dependabot.yml` as in D1, with comments. Verify it parses as YAML, and that every group pattern matches at least one package in `Directory.Packages.props`. (Done: every pattern matches. No YAML parser was available locally; GitHub validates the file, which 4.2 checks.)

## 4. Docs (design D4)

- [x] 4.1 Add "Dependency updates" to CONTRIBUTING.md, the exception and the rebase comment to `docs/git-workflow.md`, and the new script to `AGENTS.md`. Verify every relative link exists.
- [ ] 4.2 Developer step, after the pull request is merged: in GitHub, Insights, Dependency graph, Dependabot, check that the nuget, dotnet-sdk and github-actions updaters ran without errors (or wait for the first monthly run). Send back: what the log shows, or the list of Dependabot pull requests.

## 5. Record and close

- [ ] 5.1 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`, and run both script tests. Verify it exits 0.
- [ ] 5.2 Open the pull request `ci: add dependabot`. Verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive dependabot --skip-specs` as the last commit of the pull request (`docs(openspec): archive dependabot`).
- Developer step: merge the pull request, then do 4.2.
