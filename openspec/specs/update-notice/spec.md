# update-notice Specification

## Purpose
Tells riders when a newer OpenBikeClick release is available on GitHub, without downloading or installing anything and without getting in the way of a ride.

## Requirements

### Requirement: Check for a newer release at startup
When update checks are on, the app SHALL ask GitHub for this repository's published releases once each time it starts, and compare the newest eligible release with its own version. The check SHALL run in the background and SHALL NOT delay the window, the controller connection or the server.

#### Scenario: Newer release exists
- **WHEN** OpenBikeClick 0.4.1 starts, update checks are on, and release 0.5.0 is published on GitHub
- **THEN** the window, the controller and MyWhoosh work as usual, and shortly after the notice for 0.5.0 is shown

#### Scenario: Already up to date
- **WHEN** OpenBikeClick 0.5.0 starts and 0.5.0 is the newest eligible release
- **THEN** no notice is shown

### Requirement: Eligible releases
Draft releases SHALL never count. A release marked as a pre-release on GitHub SHALL count only when "Include pre-releases" is on. Releases whose tag is not `v` followed by a Semantic Version SHALL be ignored.

#### Scenario: Pre-release ignored by default
- **WHEN** OpenBikeClick 0.4.1 starts with "Include pre-releases" off, and the only newer release is 0.5.0-beta.1, marked as a pre-release
- **THEN** no notice is shown

#### Scenario: Pre-release included
- **WHEN** the same happens with "Include pre-releases" on
- **THEN** the notice for 0.5.0-beta.1 is shown and says it is a pre-release

#### Scenario: Draft
- **WHEN** the only newer release is a draft
- **THEN** no notice is shown

### Requirement: Versions compared by Semantic Versioning
Versions SHALL be ordered by Semantic Versioning precedence: numerically part by part, and a pre-release before the version it leads to. Build metadata SHALL be ignored. The app's own version counts as it is shown on the Settings page, including a pre-release label such as `-dev` or `-beta.1`.

#### Scenario: Numeric order
- **WHEN** OpenBikeClick 0.9.0 runs and release 0.10.0 is published
- **THEN** 0.10.0 is announced as newer

#### Scenario: Final release after a pre-release
- **WHEN** OpenBikeClick 0.5.0-beta.2 runs and release 0.5.0 is published
- **THEN** 0.5.0 is announced as newer, whether or not pre-releases are included

#### Scenario: Next pre-release
- **WHEN** OpenBikeClick 0.5.0-beta.1 runs with pre-releases included, and pre-release 0.5.0-beta.2 is published
- **THEN** 0.5.0-beta.2 is announced

### Requirement: Non-blocking notice
A newer release SHALL be announced by a closable message bar at the bottom of the window, below the page shown, on every page. It SHALL read "OpenBikeClick <version> is available." and, for a pre-release, add "This is a pre-release.". It SHALL NOT be a dialog, take keyboard focus, or download or install anything. Screen readers SHALL announce it once.

#### Scenario: Notice on every page
- **WHEN** the notice for 0.5.0 is shown and the user moves from Status to Devices and to Settings
- **THEN** the notice stays at the bottom of the window on each page, and the page content above it is not covered

#### Scenario: Ride not interrupted
- **WHEN** the notice appears while the rider shifts with the controller
- **THEN** the shifts still reach MyWhoosh and keyboard focus stays where it was

### Requirement: Release page link
The notice SHALL offer a "View release" button that opens the release's GitHub page in the default browser. The notice SHALL stay open after the button is used.

#### Scenario: Open the release page
- **WHEN** the user clicks "View release" in the notice for 0.5.0
- **THEN** the GitHub page of release v0.5.0 opens in the default browser, and the app and the notice stay as they were

### Requirement: Closing the notice
The notice SHALL have a close button named "Close update notice". Once closed, it SHALL NOT be shown again until the app is started again.

#### Scenario: Dismiss
- **WHEN** the user closes the notice
- **THEN** it disappears, the page below takes its space, and no notice is shown again until the next start

### Requirement: Silent failures
If the check fails (no network, GitHub unavailable or rate-limited, a timeout, an unexpected response), the app SHALL show nothing, keep working normally, and write the reason to the log file.

#### Scenario: Offline
- **WHEN** the app starts without a network connection and update checks are on
- **THEN** no error and no notice is shown, the controller and MyWhoosh work, and the log file records why the check failed

### Requirement: Update switches
The app SHALL offer "Check for updates when OpenBikeClick starts" (on by default) and "Include pre-releases" (off by default). "Include pre-releases" SHALL be unavailable while checks are off. Changes SHALL be saved at once and apply from the next start. With checks off, the app SHALL NOT contact GitHub or any other server on the internet.

#### Scenario: Checks turned off
- **WHEN** the user turns off "Check for updates when OpenBikeClick starts" and starts the app again
- **THEN** the app makes no request to the internet and shows no notice, and the log file records that the check was skipped

#### Scenario: Pre-releases switch unavailable
- **WHEN** update checks are off
- **THEN** "Include pre-releases" keeps its saved state but cannot be changed

### Requirement: Minimal data sent
The check SHALL be a single HTTPS GET request to the GitHub Releases API of the OpenBikeClick repository. Apart from what any HTTPS request carries (such as the IP address), it SHALL send only a User-Agent naming OpenBikeClick and its version, and nothing about the PC, the controller, MyWhoosh, the rider or the settings.

#### Scenario: What is sent
- **WHEN** an update check runs
- **THEN** exactly one request goes to `api.github.com` for the releases of `petrjancar/OpenBikeClick`, and it carries no controller, PC or user information
