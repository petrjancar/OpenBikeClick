# settings Specification

## Purpose

Stores the few things the app must remember between runs (the chosen controller and the raw dump switch) in a JSON file in the user's local app data, with safe defaults when the file is missing or damaged.

## Requirements

### Requirement: Settings file location
The system SHALL store its settings as JSON in `%LocalAppData%\OpenBikeClick\settings.json` and SHALL NOT use package-only storage (FR-25). It SHALL create the folder when it does not exist.

#### Scenario: First run
- **WHEN** the app starts and `%LocalAppData%\OpenBikeClick` does not exist
- **THEN** the folder is created when the settings are first saved

### Requirement: Remembered controller
The settings SHALL hold the chosen controller's Bluetooth address, model and display name (FR-9), and whether to connect to it when the app starts, on by default. Choosing a controller SHALL save it with that choice on; forgetting it SHALL remove it with its choice. A change of the choice SHALL be saved at once.

#### Scenario: Controller chosen
- **WHEN** the user connects to a right-hand Click V2 from the device list
- **THEN** its address, model and name are saved with "Connect when the app starts" ticked, and the next start reconnects to it

#### Scenario: Controller forgotten
- **WHEN** the user forgets the remembered controller
- **THEN** no controller is saved, and the next start connects to none

#### Scenario: Box cleared
- **WHEN** the user clears "Connect when the app starts" for the remembered controller
- **THEN** the setting is saved at once, and the next start does not connect until the user asks

#### Scenario: Settings file without the choice
- **WHEN** the app starts with a `settings.json` that remembers a controller but was written by a version without the choice
- **THEN** the controller is remembered with "Connect when the app starts" ticked

### Requirement: Raw dump switch
The settings SHALL hold the raw BLE dump switch, off by default. A change SHALL be saved at once and SHALL take effect without restarting the app.

#### Scenario: Switch turned on
- **WHEN** the user turns the raw BLE dump on
- **THEN** the setting is saved and the next notification from the controller is logged as hex

### Requirement: Missing or damaged settings file
When the settings file is missing, empty or not valid JSON, the system SHALL start with defaults (no controller, raw dump off, update checks on, pre-releases off, not kept running when the window is closed), log a warning for a damaged file, and SHALL NOT crash. Unknown fields SHALL be ignored.

#### Scenario: Damaged file
- **WHEN** the app starts and `settings.json` holds text that is not valid JSON
- **THEN** the app starts with no remembered controller, the raw dump off, update checks on, pre-releases off and "Keep running when the window is closed" off, and the log records that the settings file could not be read

#### Scenario: Remembered controller is not supported
- **WHEN** the settings name a controller that is not a right-hand Click V2
- **THEN** the system treats it as no remembered controller

### Requirement: Safe writes
Saving the settings SHALL replace the file as a whole, so that a crash or power loss while saving leaves either the old or the new settings, never a partial file.

#### Scenario: Save interrupted
- **WHEN** saving is interrupted before it completes
- **THEN** the next start reads the previous settings

### Requirement: Update switches saved
The settings SHALL hold the two update switches: checking for updates at startup, on by default, and including pre-releases, off by default. A change SHALL be saved at once.

#### Scenario: Switches changed
- **WHEN** the user turns on "Include pre-releases"
- **THEN** the setting is saved at once, and the next start includes pre-releases in the check

#### Scenario: Older settings file
- **WHEN** the app starts with a `settings.json` written by a version without the update switches
- **THEN** update checks are on and pre-releases are off, and the remembered controller and the raw dump switch are kept

### Requirement: Keep running switch saved
The settings SHALL hold whether the app keeps running when its window is closed, off by default. A change SHALL be saved at once and SHALL take effect without restarting the app.

#### Scenario: Switch turned on
- **WHEN** the user turns on "Keep running when the window is closed"
- **THEN** the setting is saved at once, and it is still on after the next start

#### Scenario: Settings file without the switch
- **WHEN** the app starts with a `settings.json` written by a version without the switch
- **THEN** the switch is off, and all other settings are kept
