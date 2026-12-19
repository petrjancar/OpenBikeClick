## ADDED Requirements

### Requirement: Keep running switch saved
The settings SHALL hold whether the app keeps running when its window is closed, off by default. A change SHALL be saved at once and SHALL take effect without restarting the app.

#### Scenario: Switch turned on
- **WHEN** the user turns on "Keep running when the window is closed"
- **THEN** the setting is saved at once, and it is still on after the next start

#### Scenario: Settings file without the switch
- **WHEN** the app starts with a `settings.json` written by a version without the switch
- **THEN** the switch is off, and all other settings are kept

## MODIFIED Requirements

### Requirement: Missing or damaged settings file
When the settings file is missing, empty or not valid JSON, the system SHALL start with defaults (no controller, raw dump off, update checks on, pre-releases off, not kept running when the window is closed), log a warning for a damaged file, and SHALL NOT crash. Unknown fields SHALL be ignored.

#### Scenario: Damaged file
- **WHEN** the app starts and `settings.json` holds text that is not valid JSON
- **THEN** the app starts with no remembered controller, the raw dump off, update checks on, pre-releases off and "Keep running when the window is closed" off, and the log records that the settings file could not be read

#### Scenario: Remembered controller is not supported
- **WHEN** the settings name a controller that is not a right-hand Click V2
- **THEN** the system treats it as no remembered controller
