# Spec Delta

## MODIFIED Requirements

### Requirement: Semantic version kept in the project
The project SHALL hold the version of the next release as `X.Y.Z`, following Semantic Versioning. A released app SHALL show that version on its Settings page and in its log, and Windows SHALL list the installed app with the same version. Every other build SHALL show a pre-release of it: `X.Y.Z-dev` when built locally, and `X.Y.Z-dev.N` when the CI builds the installer, where N is the CI run number. The CI SHALL fail when the project's version has already been released from another commit; it SHALL NOT fail for the commit that the release tag points to.

#### Scenario: Released app
- **WHEN** the app installed from `OpenBikeClick-1.2.3-setup.exe` shows its Settings page
- **THEN** the page shows version 1.2.3, and Windows Settings lists OpenBikeClick with version 1.2.3

#### Scenario: Development build
- **WHEN** the project's version is 1.2.3 and the app is started with `dotnet run`
- **THEN** the Settings page shows version 1.2.3-dev

#### Scenario: Installer from a pull request
- **WHEN** the project's version is 1.2.3 and CI run 57 builds the installer
- **THEN** the installer is `OpenBikeClick-1.2.3-dev.57-setup.exe`, and the installed app shows version 1.2.3-dev.57 on its Settings page and in Windows Settings

#### Scenario: Version already released
- **WHEN** the tag `v1.2.3` exists and a pull request leaves the project's version at 1.2.3
- **THEN** the CI fails with a message that asks to raise the version

#### Scenario: Tag pushed while the CI of its commit runs
- **WHEN** the CI of a commit on `main` with version 1.2.3 is running and the tag `v1.2.3` is pushed on that commit
- **THEN** the CI of that commit passes
