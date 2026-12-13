## Why

Dependabot opened PR 13, which moves `global.json` from .NET SDK 10.0.202 to 11.0.101. A new major SDK is a deliberate step, not a routine monthly update. The SDK decides which .NET runtime the installer ships, it brings new analyzers whose warnings fail the build here, and .NET 10 is the long-term support release the app targets. The developer chose to close the update and keep only SDK updates within .NET 10. The project's version moves to 0.5.1 in the same pull request, because v0.5.0 is released and `build-test` fails until the version is raised.

## What Changes

- `.github/dependabot.yml`: the `dotnet-sdk` updater ignores major versions (`version-update:semver-major` for every dependency), so it proposes only feature bands and patches of .NET 10 (10.0.x). The `nuget` and `github-actions` updaters are unchanged.
- PR 13 is closed with the comment `@dependabot ignore this major version`, which also stores the choice in Dependabot itself.
- CONTRIBUTING.md, Dependency updates: SDK updates stay within the current major version, and moving to a new .NET is its own change.
- `src/OpenBikeClick.App/OpenBikeClick.App.csproj`: `<VersionPrefix>` 0.5.1, so builds are pre-releases of the next version (`0.5.1-dev`).
- No change to the app, its behaviour or any spec.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. Tooling and docs only (`skip_specs: true`).

## Impact

- Dependabot configuration and its docs.
- Every build after this change shows version 0.5.1-dev or 0.5.1-dev.N.
- Outward step: a comment on PR 13 on GitHub, which closes it.
