# Tasks

## 1. Version check (spec distribution)

- [ ] 1.1 Add `.github/scripts/test-get-version.ps1`. It builds a scratch repository with a bare remote and a project file of version 1.2.3, runs `get-version.ps1` in it and checks:
  - no tag: prints `1.2.3`, exit code 0, and `$LASTEXITCODE` is 0 afterwards in the calling session;
  - tag `v1.2.3` on another commit: fails asking to raise the version;
  - annotated tag `v1.2.3` on the built commit: prints `1.2.3`;
  - lightweight tag `v1.2.3` on the built commit: prints `1.2.3`;
  - `-Tag v1.2.3` prints `1.2.3`; `-Tag v1.2.4` and `-Tag v1.2` fail.

  Verify that it fails against the current script for the two cases of a tag on the built commit, and passes for the others.
- [ ] 1.2 Change `get-version.ps1`: without `-Tag`, a tag of the project's version passes when the commit it points to is the commit being built. Verify the test of 1.1 passes.
- [ ] 1.3 Raise the version in `OpenBikeClick.App.csproj` to 0.4.1, because `v0.4.0` is released. Verify `dotnet build -c Release` has 0 warnings, `dotnet test -c Release` passes, and `get-version.ps1` prints `0.4.1`.

## 2. CI and docs

- [ ] 2.1 Run `test-get-version.ps1` in `build-test` before the Version step. Update the release section of `docs/git-workflow.md` and the script list in `AGENTS.md`. Verify `build-test` passes on the pull request.
- [ ] 2.2 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.

## Workflow follow-up

- Archive the change with `openspec archive release-commit-version-check` as the last commit of the pull request (`docs(openspec): archive release-commit-version-check`), before it is merged.
- Developer step: merge the pull request. The CI of `main` then passes again; the red run of `v0.4.0` stays in the history.
