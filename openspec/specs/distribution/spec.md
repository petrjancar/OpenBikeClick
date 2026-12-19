# distribution Specification

## Purpose
Gets the app to a rider's PC and off it again: a version tag publishes an installer as a GitHub Release, and the installer sets the app up for one user without admin rights, replaces older versions, and uninstalls cleanly.

## Requirements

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
The project SHALL hold the version of the next release, `X.Y.Z`, following Semantic Versioning. A released app SHALL show its version on its Settings page and in its log, and Windows SHALL list the app with it. Other builds SHALL show a pre-release of it: `X.Y.Z-dev` locally and `X.Y.Z-dev.N` from the CI, N being the run number. The CI SHALL fail when the version was released from another commit, except on the commit of the release tag; a pre-release tag does not count as the release.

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

### Requirement: Per-user installation without admin rights
The installer SHALL install the app for the current user only, without asking for admin rights, and SHALL NOT need .NET or any other component to be installed first (FR-27). It SHALL add a Start menu shortcut named "OpenBikeClick".

#### Scenario: Standard user on a clean PC
- **WHEN** a user without admin rights runs the installer on a Windows 11 x64 PC without .NET
- **THEN** the app is installed with no admin prompt, and starts from the "OpenBikeClick" Start menu shortcut

### Requirement: Supported Windows only
The installer SHALL refuse to install on Windows versions older than Windows 11 and on PCs that are not x64, and SHALL say why.

#### Scenario: Windows 10
- **WHEN** the installer is run on Windows 10
- **THEN** it shows that a newer Windows is required and installs nothing

### Requirement: Licence terms
The installer SHALL show the licence of OpenBikeClick and the Windows App SDK terms, and SHALL install only after the user accepts them. The installed app SHALL include the licence texts of the third-party components it ships.

#### Scenario: Terms not accepted
- **WHEN** the user does not accept the licence terms
- **THEN** the installer does not continue, and installs nothing

#### Scenario: Licence texts installed
- **WHEN** the app is installed
- **THEN** its folder holds the MIT licence of OpenBikeClick and a notice that lists every third-party component with its version and licence

### Requirement: Installing over an existing version
Running an installer when OpenBikeClick is already installed SHALL replace the installed app with the installer's version, newer or older, and SHALL keep the settings and logs. Windows SHALL list the app once.

#### Scenario: Upgrade
- **WHEN** version 1.2.3 is installed with a remembered controller and the user runs the installer of version 1.3.0
- **THEN** the app is version 1.3.0, reconnects to the remembered controller, and is listed once in Windows Settings

### Requirement: Running app
When the app is running, the installer and the uninstaller SHALL ask the user to close it and SHALL change nothing until it is closed or the user cancels. They SHALL NOT close the app themselves, because a ride may be in progress. The question SHALL say how to quit the app when its window is closed and only its icon next to the clock is left.

#### Scenario: Upgrade during a ride
- **WHEN** the user runs the installer while the app is running
- **THEN** the installer asks the user to close OpenBikeClick, and the running app keeps working

#### Scenario: Cancelled
- **WHEN** the user cancels at that question
- **THEN** the installed version is unchanged

#### Scenario: App running without its window
- **WHEN** the user runs the installer or the uninstaller while the app runs with its window hidden
- **THEN** the question says to right-click the icon next to the clock and choose Quit, and after that the user can continue

### Requirement: Uninstalling
The installer SHALL register an uninstaller in Windows (FR-27). Uninstalling SHALL remove the app's files, the Start menu shortcut, the Windows app entry and the entry that starts the app with Windows, and SHALL keep the settings and logs in `%LocalAppData%\OpenBikeClick`.

#### Scenario: Uninstall
- **WHEN** the user uninstalls OpenBikeClick in Windows Settings
- **THEN** the app's folder, the shortcut and the entry are gone, and `%LocalAppData%\OpenBikeClick` is unchanged

#### Scenario: Uninstall with Start with Windows on
- **WHEN** "Start with Windows" is on and the user uninstalls the app
- **THEN** Windows no longer lists OpenBikeClick among the startup apps and starts nothing at the next sign-in

### Requirement: No automatic installs
The app SHALL NOT download or install new versions. It MAY look for a newer release and announce it, as the `update-notice` capability describes. A new version is installed by running its installer.

#### Scenario: Newer release exists
- **WHEN** the app runs and announces a newer GitHub Release
- **THEN** the app downloads nothing and keeps its version until the rider runs the new installer

### Requirement: Start with Windows kept over an upgrade
The installer SHALL NOT turn "Start with Windows" on or off. An upgrade SHALL leave it as the user set it.

#### Scenario: Upgrade with the switch on
- **WHEN** "Start with Windows" is on and the user installs a newer version
- **THEN** the switch is still on, and the new version starts at the next sign-in

#### Scenario: Install with the switch off
- **WHEN** the user installs the app, for the first time or over an older version with the switch off
- **THEN** Windows does not start the app at the next sign-in
