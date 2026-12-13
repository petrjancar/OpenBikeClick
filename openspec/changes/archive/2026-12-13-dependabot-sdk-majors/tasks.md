## 1. Version

- [x] 1.1 Set `<VersionPrefix>` to 0.5.1 and the CONTRIBUTING example to `0.5.1-dev`. Verify `pwsh .github/scripts/get-version.ps1` prints 0.5.1 and the build passes. Commit `chore(distribution): set version 0.5.1`.

## 2. Dependabot

- [x] 2.1 Add to the `dotnet-sdk` updater an `ignore` entry with `dependency-name: "*"` and `update-types: ["version-update:semver-major"]`, with a comment saying why. Verify the indentation matches the other entries. No YAML parser is available locally; GitHub's check of the file is task 3.2.
- [x] 2.2 Update CONTRIBUTING.md, Dependency updates: the SDK updates stay within the current major version, and a new major .NET is its own OpenSpec change. Commit `ci(deps): ignore major updates of the dotnet sdk`.
- [x] 2.3 Comment `@dependabot ignore this major version` on PR 13. Verify that Dependabot closes it. (Dependabot did not react within 7 minutes, neither closing it nor adding a reaction; with the developer's choice, PR 13 was closed by hand with a comment pointing to this change.)

## 3. Verify and open the pull request

- [x] 3.1 Check that every commit builds and passes the tests: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Open the pull request `ci(deps): ignore major updates of the dotnet sdk`, and verify `build-test`, `commit-messages` and `pr-title` pass.
- [ ] 3.2 Developer step, after merge: in GitHub, Insights, Dependency graph, Dependabot, check that the `dotnet-sdk` updater (and `nuget` and `github-actions`) ran without errors, and that no new pull request for SDK 11 appears. This also completes task 4.2 of the archived `dependabot` change. Send back what the log shows.

Outside the tracked tasks:

- Archive the change with `openspec archive dependabot-sdk-majors --skip-specs` as the last commit of the pull request, after the developer's go-ahead.
