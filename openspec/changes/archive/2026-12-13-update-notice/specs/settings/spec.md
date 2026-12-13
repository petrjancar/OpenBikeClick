## ADDED Requirements

### Requirement: Update switches saved
The settings SHALL hold the two update switches: checking for updates at startup, on by default, and including pre-releases, off by default. A change SHALL be saved at once.

#### Scenario: Switches changed
- **WHEN** the user turns on "Include pre-releases"
- **THEN** the setting is saved at once, and the next start includes pre-releases in the check

#### Scenario: Older settings file
- **WHEN** the app starts with a `settings.json` written by a version without the update switches
- **THEN** update checks are on and pre-releases are off, and the remembered controller and the raw dump switch are kept

## MODIFIED Requirements

### Requirement: Missing or damaged settings file
When the settings file is missing, empty or not valid JSON, the system SHALL start with defaults (no controller, raw dump off, update checks on, pre-releases off), log a warning for a damaged file, and SHALL NOT crash. Unknown fields SHALL be ignored.

#### Scenario: Damaged file
- **WHEN** the app starts and `settings.json` holds text that is not valid JSON
- **THEN** the app starts with no remembered controller, the raw dump off, update checks on and pre-releases off, and the log records that the settings file could not be read

#### Scenario: Remembered controller is not supported
- **WHEN** the settings name a controller that is not a right-hand Click V2
- **THEN** the system treats it as no remembered controller
