# Design

## Context

- **Dependencies:** `Directory.Packages.props` (central package management): Microsoft.Windows.CsWin32, CommunityToolkit.Mvvm, Microsoft.Extensions.Hosting, Microsoft.Extensions.Logging.Abstractions, Microsoft.WindowsAppSDK.WinUI, coverlet.MTP, Microsoft.Extensions.TimeProvider.Testing, xunit.v3. `.config/dotnet-tools.json`: dotnet-reportgenerator-globaltool. `global.json`: SDK 10.0.202 with `rollForward: latestFeature`. Workflows use actions/checkout, actions/setup-dotnet, actions/upload-artifact and actions/download-artifact.
- **The SDK decides the shipped runtime.** `ci.yml` and `release.yml` install the SDK named in `global.json`, and the self-contained publish takes its runtime from that SDK. Raising `global.json` is how a .NET runtime fix reaches the installer.
- **Checks on every pull request:** `build-test`, `commit-messages` and `pr-title` are required on `main`, the branch must be up to date, and merging creates a merge commit whose title is the pull request title (`docs/git-workflow.md`).
- **`check-commits.ps1`** checks type, scope, a lowercase first letter of the description, no final period, at most 72 characters for a commit header and 64 for a pull request title, and no merge commits. It has no test today.
- **Dependabot titles** with `commit-message: prefix: chore, include: scope` look like `chore(deps): bump the test group with 2 updates`, but a group with a single update gets `chore(deps): bump <package> from <old> to <new> in the <group> group`, often 80 to 95 characters (seen in public repositories, December 2026).

## Goals / Non-Goals

**Goals:**
- A few update pull requests a month, grouped so related packages move together.
- Dependabot pull requests pass the required checks without hand edits when the update itself is fine.

**Non-Goals:**
- Merging updates automatically; the developer reviews and merges each pull request.
- Security alerts and security updates; they are repository settings, not this file. The developer may turn them on separately.
- Making a release after an update; that stays the developer's choice (`docs/git-workflow.md`, Releasing).

## Decisions

### D1. dependabot.yml

```yaml
version: 2
updates:
  - package-ecosystem: nuget          # Directory.Packages.props and .config/dotnet-tools.json
    directory: /
    schedule: { interval: monthly }
    open-pull-requests-limit: 5
    commit-message: { prefix: chore, include: scope }
    groups:
      windows-app-sdk: { patterns: [Microsoft.WindowsAppSDK*, Microsoft.Windows.CsWin32] }
      test: { patterns: [xunit*, coverlet.*, Microsoft.Extensions.TimeProvider.Testing] }
      other: { patterns: ["*"] }
  - package-ecosystem: dotnet-sdk     # global.json
    directory: /
    schedule: { interval: monthly }
    commit-message: { prefix: chore, include: scope }
  - package-ecosystem: github-actions
    directory: /
    schedule: { interval: monthly }
    commit-message: { prefix: chore, include: scope }
    groups:
      actions: { patterns: ["*"] }
```

Written out in block style with comments, like WinParted's. The Windows App SDK and CsWin32 have their own group because their updates can change the UI or the native calls, which CI builds but does not look at; they need a manual run before merging. `include: scope` gives the scope `deps`, which `AGENTS.md` already lists.

Alternative: weekly updates. Rejected: more pull requests than a one-person project needs, as in WinParted.

### D2. Length exception for Dependabot

`check-commits.ps1` skips the length rule, and only that rule:

- **Range mode:** for a commit whose author email is `49699333+dependabot[bot]@users.noreply.github.com`, the address Dependabot commits with. The script reads it with `git log --format='%H%x09%ae%x09%s'`.
- **Title mode:** when the new optional parameter `-Author` is `dependabot[bot]`. `pr-title.yml` passes `github.event.pull_request.user.login` through an environment variable, never interpolated into the script.

The merge commit of such a pull request has a header longer than 72 characters. `docs/git-workflow.md` names this as the one exception.

Anyone could put Dependabot's email in a commit, but that only lifts the length limit; the format rules and review still apply.

Alternative: the developer shortens each long title before merging. Rejected: the commit inside the pull request keeps its long header, so `commit-messages` would still fail, and rewriting Dependabot's commit makes it stop updating the pull request.

Alternative: shorter group names. Rejected: they shorten the title by a few characters, and package names alone exceed the limit.

### D3. Test for check-commits.ps1

`.github/scripts/test-check-commits.ps1`, in the style of `test-get-version.ps1`: it runs the script in `-Title`, `-Header` and `-Base/-Head` mode against a scratch git repository and checks the exit codes. Cases:

- valid and invalid headers (unknown type, upper-case description, final period, 73 characters);
- a 65-character title fails, and passes with `-Author dependabot[bot]`; an upper-case description fails even then;
- a merge commit in the range fails;
- a long commit by Dependabot's email passes, the same commit by another author fails.

It ends with `exit 0` (the GitHub Actions pwsh wrapper exits with the last native exit code). `ci.yml` runs it in `build-test`, next to "Test the version script".

### D4. Docs

- CONTRIBUTING.md, a new section "Dependency updates": what Dependabot opens and when; CI must pass; for the `windows-app-sdk` group, also run the app and look at the three pages before merging; if a shipped package changes its licence, the installer build fails and the update waits; comment `@dependabot rebase` when the branch is out of date, instead of "Update branch".
- `docs/git-workflow.md`, "How this repo enforces it": the length exception and the rebase comment.
- `AGENTS.md`: `test-check-commits.ps1` in the scripts list.

### D5. Commits

`ci: test the commit message checks` (the test, with the CI step), `ci: allow long dependabot titles` (the exception, its test cases, pr-title.yml), `ci(deps): add dependabot` (dependabot.yml), `docs: describe dependency updates`, then the archive. Branch `ci/dependabot`.

## Risks / Trade-offs

- [A Windows App SDK update breaks the UI without failing CI] → Its own group, and CONTRIBUTING.md asks for a manual run before merging.
- [An SDK update changes the build, for example new analyzer warnings, which are errors here] → CI fails on the Dependabot pull request, and the developer fixes or postpones it.
- [Dependabot does not pick up `.config/dotnet-tools.json` or `global.json`] → The first monthly run shows it; task 4.2 asks the developer to check the Dependabot log after the first run.
- [Long merge commit headers on `main`] → Only for Dependabot pull requests, and documented.
