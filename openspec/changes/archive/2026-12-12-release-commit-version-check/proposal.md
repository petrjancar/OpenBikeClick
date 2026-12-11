# Proposal

## Why

The CI of `main` failed for the commit of release `v0.4.0` (run 48895436911). The developer pushed the tag while that run was still going, and the version check, which fails once the project's version is released, then saw the tag. The check cannot tell the released commit from a later one, so whether CI on `main` passes depends on when the tag is pushed.

## What Changes

- **Version check:** passes when the release tag of the project's version points to the commit being built, because that commit is the release itself. Every other commit still fails until the version is raised, as before.
- **Regression test** for the version script, run in CI: no tag, a tag on another commit, an annotated and a lightweight tag on the built commit, and the tag checks of a release.
- **Version 0.4.1:** `v0.4.0` is out, so this pull request raises the version, as `docs/git-workflow.md` asks. The developer still chooses the version of the next release.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `distribution`: the requirement "Semantic version kept in the project" also covers the commit of a release.

## Impact

- `.github/scripts/get-version.ps1`, a new `.github/scripts/test-get-version.ps1`, `.github/workflows/ci.yml`.
- `src/OpenBikeClick.App/OpenBikeClick.App.csproj`: version 0.4.1.
- `docs/git-workflow.md`, `AGENTS.md` (script list).
- No change to the app's behaviour or to `release.yml`.
