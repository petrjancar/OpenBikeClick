## MODIFIED Requirements

### Requirement: Release from a version tag
Pushing a tag `vX.Y.Z`, where X, Y and Z are whole numbers, SHALL build the app from the tagged commit, run the tests, and publish a GitHub Release named after the tag, with the installer `OpenBikeClick-X.Y.Z-setup.exe` attached (FR-26). Pushing a tag `vX.Y.Z-beta.N`, where N is a whole number, SHALL do the same and mark the GitHub Release as a pre-release, with the installer `OpenBikeClick-X.Y.Z-beta.N-setup.exe`.

#### Scenario: Version tag pushed
- **WHEN** the tag `v1.2.3` is pushed on a commit of `main` and the tests pass
- **THEN** a GitHub Release `v1.2.3` is published with `OpenBikeClick-1.2.3-setup.exe` attached

#### Scenario: Pre-release tag pushed
- **WHEN** the tag `v1.2.3-beta.1` is pushed on a commit of `main` whose project version is 1.2.3, and the tests pass
- **THEN** a GitHub Release `v1.2.3-beta.1` is published, marked as a pre-release, with `OpenBikeClick-1.2.3-beta.1-setup.exe` attached, and the latest release on GitHub stays as it was

#### Scenario: Tests fail
- **WHEN** a version tag is pushed and a test or the installer check fails
- **THEN** no GitHub Release is published

### Requirement: Invalid tags publish nothing
The release build SHALL fail and publish nothing when a tag starting with `v` is neither of the form `vX.Y.Z` nor `vX.Y.Z-beta.N`, when its X.Y.Z differs from the version in the project, or when the tagged commit is not on `main`.

#### Scenario: Malformed tag
- **WHEN** the tag `v1.2`, `v1.2.3-beta` or `v1.2.3-rc.1` is pushed
- **THEN** the release build fails with a message that names the expected forms, and no GitHub Release is published

#### Scenario: Commit not on main
- **WHEN** the tag `v1.2.3` is pushed on a commit that `main` does not contain
- **THEN** the release build fails with a message that says so, and no GitHub Release is published

#### Scenario: Tag differs from the project's version
- **WHEN** the tag `v1.2.4` or `v1.2.4-beta.1` is pushed on a commit whose project version is 1.2.3
- **THEN** the release build fails with a message that names both versions, and no GitHub Release is published

### Requirement: Semantic version kept in the project
The project SHALL hold the version of the next release, `X.Y.Z`, following Semantic Versioning. A released app SHALL show it on its Settings page and in its log, and Windows SHALL list the app with it; an app from a pre-release shows `X.Y.Z-beta.N`. Other builds SHALL show a pre-release of it: `X.Y.Z-dev` when built locally and `X.Y.Z-dev.N` from the CI, where N is the run number. The CI SHALL fail when the version was released from another commit, but not for the commit that the release tag points to. A pre-release of the version SHALL NOT count as its release.

#### Scenario: Released app
- **WHEN** the app installed from `OpenBikeClick-1.2.3-setup.exe` shows its Settings page
- **THEN** the page shows version 1.2.3, and Windows Settings lists OpenBikeClick with version 1.2.3

#### Scenario: App from a pre-release
- **WHEN** the app installed from `OpenBikeClick-1.2.3-beta.1-setup.exe` shows its Settings page
- **THEN** the page shows version 1.2.3-beta.1

#### Scenario: Development build
- **WHEN** the project's version is 1.2.3 and the app is started with `dotnet run`
- **THEN** the Settings page shows version 1.2.3-dev

#### Scenario: Installer from a pull request
- **WHEN** the project's version is 1.2.3 and CI run 57 builds the installer
- **THEN** the installer is `OpenBikeClick-1.2.3-dev.57-setup.exe`, and the installed app shows version 1.2.3-dev.57 on its Settings page and in Windows Settings

#### Scenario: Version already released
- **WHEN** the tag `v1.2.3` exists and a pull request leaves the project's version at 1.2.3
- **THEN** the CI fails with a message that asks to raise the version

#### Scenario: Only a pre-release published
- **WHEN** the tag `v1.2.3-beta.1` exists, `v1.2.3` does not, and a pull request leaves the project's version at 1.2.3
- **THEN** the CI passes

#### Scenario: Tag pushed while the CI of its commit runs
- **WHEN** the CI of a commit on `main` with version 1.2.3 is running and the tag `v1.2.3` is pushed on that commit
- **THEN** the CI of that commit passes

### Requirement: No automatic installs
The app SHALL NOT download or install new versions. It MAY look for a newer release and announce it, as the `update-notice` capability describes. A new version is installed by running its installer.

#### Scenario: Newer release exists
- **WHEN** the app runs and announces a newer GitHub Release
- **THEN** the app downloads nothing and keeps its version until the rider runs the new installer

## RENAMED Requirements

- FROM: `### Requirement: No automatic updates`
- TO: `### Requirement: No automatic installs`
