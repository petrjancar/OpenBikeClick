# Git Workflow: Conventional Commits + Semi-Linear History

Dec 7, 2026 · Petr

> Markdown version of the original git workflow document, adapted for GitHub. The section [How this repo enforces it](#how-this-repo-enforces-it) describes the GitHub settings and CI checks that apply the rules here.

## Overview

Every change reaches `main` through a pull request (PR). Its commits follow the Conventional Commits format. Before merging, the branch is rebased onto the latest `main` and then joined with an explicit merge commit. The result is a history in which each PR is a short, self-contained "bubble" of well-described commits, and `main` reads as a clean sequence of merged PRs.

## Conventional Commits

Each commit message starts with a type, an optional scope and a short description: `type(scope): description`. A breaking change is marked with `!` after the type or a `BREAKING CHANGE:` footer.

| Type | When to use it | Example |
|---|---|---|
| `feat` | A new capability users will notice | `feat(obc-server): add tcp server` |
| `fix` | A bug fix | `fix(button-input): ignore repeated release` |
| `refactor` | Code change with no change in behaviour | `refactor(obc-server): extract message encoder` |
| `docs` | Documentation only | `docs: describe merge rules` |
| `test` | Adding or fixing tests | `test(button-input): cover held button` |
| `ci` | CI configuration and pipelines | `ci: cache nuget packages` |
| `chore` | Upkeep: dependencies, tooling, mass auto-formatting | `chore(deps): bump xunit to 3.1` |
| `revert` | Undoing an earlier commit; reference the reverted commit | `revert: feat(obc-server): add tcp server` |

In this repo the scope is the OpenSpec capability the commit belongs to (for example `obc-server`, `button-input`, `controller-connection`), or `ci`, `deps`, `docs` or `openspec` for upkeep. The scope is optional.

### Message header rules

1. **Use lowercase** for type, scope and description.
2. **Use the imperative mood** in the description: `add`, not `added` or `adds`.
3. **No period** at the end of the line.
4. **Keep the header under 72 characters** for readable Git history.

The merge commit uses the same format and references the PR, for example `feat(obc-server): add tcp server (#12)`. Because messages are machine-readable, release tools can derive the next version number and the changelog automatically.

On GitHub, pull requests and issues share one number sequence and are both referenced as `#123`. GitHub turns the reference into a link, so the history leads straight to the PR's discussion and review.

## Branch naming

Branches are named `type/short-description`, using the same types as commit messages, so a branch name tells at a glance what kind of change the PR brings. For an OpenSpec change, the description is the change name: `feat/click-reader` for the change `click-reader`.

| Type | Example |
|---|---|
| `feat` | `feat/click-reader` |
| `fix` | `fix/duplicate-release` |
| `refactor` | `refactor/message-encoder` |
| `docs` | `docs/merge-rules` |
| `test` | `test/held-button` |
| `ci` | `ci/bootstrap-repo` |
| `chore` | `chore/bump-xunit` |

1. **Use lowercase and hyphens** (kebab-case): no spaces, accents or special characters other than `/` and `-`.
2. **Keep the description short**: 2–5 words that say what the branch is about.
3. **Delete the branch after merging**; branches are short-lived.

## Semi-linear history

A feature branch usually starts from an older commit of `main` while other work lands in the meantime.

Starting state: the feature branch forked from A, `main` moved on to B.

```mermaid
gitGraph
    commit id: "A"
    branch feature
    checkout main
    commit id: "B"
    checkout feature
    commit id: "C"
    commit id: "D"
    commit id: "E"
```

Before merging, the branch is rebased onto the current tip of `main` (B). Its commits are replayed on top as C', D', E', and then joined with a merge commit M instead of a fast-forward.

Rebase + merge commit: the PR becomes a bubble from B to M.

```mermaid
gitGraph
    commit id: "A"
    commit id: "B"
    branch feature
    checkout feature
    commit id: "C'"
    commit id: "D'"
    commit id: "E'"
    checkout main
    merge feature id: "M"
```

Nothing lands on `main` between B and M, so the branch forms a clean bubble. Repeated over many PRs, the history becomes a chain of bubbles: no crossing lines, every commit preserved, and each PR clearly delimited.

Several PRs: each is its own bubble, and `main` reads as merge commits.

```mermaid
gitGraph
    commit id: "B"
    branch pr-1
    checkout pr-1
    commit
    commit
    checkout main
    merge pr-1 id: "M1"
    branch pr-2
    checkout pr-2
    commit
    commit
    commit
    checkout main
    merge pr-2 id: "M2"
```

## Advantages

- **Readable history.** Branches never cross. Following only the first parent of `main` gives one line per PR, as clean as squash merging.
- **Fine-grained commits are kept.** Bisecting can pinpoint the exact small commit that introduced a bug, not just a large PR.
- **Easy rollback.** A whole feature is reverted by reverting its single merge commit.
- **CI tests the real result.** After the rebase, the branch is identical to what `main` will contain, so a green pipeline on the PR means a green `main`.
- **Automated releases.** Conventional messages drive semantic versioning and changelog generation.

## Disadvantages

- **Repeated rebases.** When another PR lands first, the branch must be rebased and CI rerun. On busy repositories a merge queue automates this; with one developer it is not needed.
- **History is rewritten.** Rebasing changes commit hashes and needs a force push, so a branch shared by several people needs coordination.
- **Commit discipline is required.** Every commit is kept, so "wip" and "fix typo" commits must be cleaned up with an interactive rebase before merging.
- **Uneven platform support.** GitHub has no built-in semi-linear merge method. It is approximated by allowing only merge commits and requiring branches to be up to date; see below.

## Team rules

1. One branch, one PR, one logical change; keep PRs small.
2. Every commit builds, passes tests and has a Conventional Commits message (checked in CI).
3. Review fixes go in as fixup commits and are squashed into their targets before merging.
4. Before merging, the branch is rebased onto the latest `main`; force pushes use the lease-protected variant only (`git push --force-with-lease`).
5. PRs are merged with a merge commit only, never fast-forwarded or squashed.

## How this repo enforces it

### GitHub settings

- **Merge method:** only "Create a merge commit" is enabled; squash merging and rebase merging are disabled.
- **Merge commit message:** the title is the PR title (GitHub appends ` (#123)`), the body is the PR description. Write the PR title as a Conventional Commits header of at most 64 characters, so the merge commit header stays under 72.
- **Branch protection on `main`:** changes only through pull requests; required checks `build-test`, `commit-messages` and `pr-title`; the branch must be up to date with `main` before merging; the rules apply to administrators too; force pushes to `main` and its deletion are blocked. "Require linear history" is off, because it would forbid merge commits.
- **Branches** are deleted automatically after merging.

### CI checks

| Check | Workflow | What it verifies |
|---|---|---|
| `build-test` | `ci.yml` | The solution builds, all tests pass, and the `OpenBikeClick.Core` assembly has at least 80 % line coverage; the project's version is not released yet; the installer builds, installs, reinstalls and uninstalls |
| `commit-messages` | `ci.yml` | Every commit in the PR has a valid Conventional Commits header and none is a merge commit |
| `pr-title` | `pr-title.yml` | The PR title is a valid Conventional Commits header of at most 64 characters |

Both checks use `.github/scripts/check-commits.ps1`, which `build-test` tests with `.github/scripts/test-check-commits.ps1`. Allowed types are the eight in the table above.

**Dependabot is the one exception to the length limits.** Its titles name packages and versions, for example `chore(deps): bump Microsoft.Extensions.TimeProvider.Testing from 11.1.0 to 11.2.0 in the test group`, so the script skips the length rule, and only that rule, for commits authored by Dependabot and pull requests it opened. Their merge commit headers can be longer than 72 characters. To bring a Dependabot branch up to date, comment `@dependabot rebase` on the pull request.

### What stays a manual rule

- **Imperative mood** cannot be checked by a pattern; it is a review rule.
- **Every commit builds and passes tests.** CI tests only the tip of the branch. Before merging, check every commit locally:

  ```powershell
  git fetch origin
  git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main
  ```

- **Updating an out-of-date branch.** GitHub's "Update branch" button merges `main` into the branch by default, which breaks the bubble. Use its "Update with rebase" option, or rebase locally and push with `git push --force-with-lease`. If a merge commit slips in, `commit-messages` fails.

### With OpenSpec

Each OpenSpec change is one branch and one PR. Its tasks become Conventional Commits on that branch, and archiving the change (`/opsx:archive`) is the last commit of the PR, so `main` never holds a finished change that is not archived.

## Releasing

A release is a version tag on `main`. Pushing it runs `.github/workflows/release.yml`, which builds the tagged commit, runs the tests, builds and checks the installer, and publishes a GitHub Release with `OpenBikeClick-X.Y.Z-setup.exe`. The release notes are generated from the titles of the merged pull requests.

Versions follow [Semantic Versioning](https://semver.org/). `<VersionPrefix>` in `src/OpenBikeClick.App/OpenBikeClick.App.csproj` holds the version of the next release, `X.Y.Z`. Builds that are not releases are pre-releases of it, which Semantic Versioning orders before it: a local build is `X.Y.Z-dev`, and the installer that `build-test` uploads is `X.Y.Z-dev.N`, where N is the CI run number.

1. The developer chooses the version and approves the tag. An agent never creates one without that approval.
2. If the project's version is not the chosen one, a pull request changes it first, for example `chore(distribution): set version 0.5.0`.
3. The tag is `v` followed by the project's version, and points to a commit that `main` contains. Anything else fails the workflow and publishes nothing.
4. Tag the tip of `main` and push the tag:

   ```powershell
   git fetch origin
   git tag -a v1.2.3 -m "v1.2.3" origin/main
   git push origin v1.2.3
   ```

After the release, `build-test` fails for every other commit until the version is raised, because its test builds would otherwise come before a version that is already out. The tagged commit itself passes, so the tag may be pushed while its CI on `main` still runs. The next pull request raises it: the patch number for fixes only, the minor number for new features, the major number from 1.0.0 on for changes that break existing setups.

If the workflow fails before it publishes, fix the cause on `main`, delete the tag and tag the new commit. To withdraw a published release, delete it together with its tag:

```powershell
gh release delete v1.2.3 --cleanup-tag
```

Never move a tag to another commit after its release was published; release a new version instead.

### Pre-releases

A pre-release lets riders who ask for it try the next version first. Its tag is `vX.Y.Z-beta.N`, where X.Y.Z is the project's version and N counts from 1, for example `v0.5.0-beta.1`. The workflow builds `OpenBikeClick-X.Y.Z-beta.N-setup.exe` and publishes the release marked as a pre-release, so GitHub does not make it the latest release. The app announces it only to riders who turned on **Include pre-releases**; everyone hears of the final `vX.Y.Z` release.

The steps are the same as for a release, with the same approval: tag the tip of `main` and push the tag. The project's version stays as it is, because a pre-release is not the release of X.Y.Z, and `build-test` keeps passing. A later beta, or the release itself, is tagged on a later commit of `main`.
