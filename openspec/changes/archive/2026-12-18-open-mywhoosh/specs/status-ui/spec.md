## ADDED Requirements

### Requirement: Open MyWhoosh button
The MyWhoosh card SHALL show an "Open MyWhoosh" button in every state. The button SHALL start MyWhoosh. It SHALL be enabled only when MyWhoosh from the Microsoft Store is installed for the current user and MyWhoosh is not running; otherwise it SHALL be disabled with the reason written next to it. When MyWhoosh cannot be opened, the Status page SHALL show a message bar until the next click, or until MyWhoosh runs or connects.

#### Scenario: MyWhoosh not running
- **WHEN** MyWhoosh is installed and not running, and the rider clicks "Open MyWhoosh"
- **THEN** MyWhoosh starts, and OpenBikeClick keeps running and waiting for it

#### Scenario: Two quick clicks
- **WHEN** the rider clicks "Open MyWhoosh" twice in a row
- **THEN** only one MyWhoosh starts

#### Scenario: MyWhoosh running
- **WHEN** MyWhoosh is started, from OpenBikeClick or in another way, and its window comes to the front
- **THEN** the button is disabled, whether MyWhoosh is connected or not, and the card shows "MyWhoosh is running." next to it

#### Scenario: MyWhoosh closed
- **WHEN** the rider closes MyWhoosh
- **THEN** the button is enabled as soon as MyWhoosh has ended and the text next to it disappears

#### Scenario: MyWhoosh not installed
- **WHEN** the Microsoft Store version of MyWhoosh is not installed for the current user and no MyWhoosh is running
- **THEN** the button is disabled and the card shows "MyWhoosh is not installed." next to it

#### Scenario: MyWhoosh installed while the app runs
- **WHEN** the rider installs MyWhoosh and returns to the OpenBikeClick window
- **THEN** the button becomes enabled and the text next to it disappears, without restarting the app

#### Scenario: MyWhoosh cannot be opened
- **WHEN** the rider clicks "Open MyWhoosh" and Windows cannot start it
- **THEN** a message bar shows "Could not open MyWhoosh" and "Start it from the Start menu.", and the log file records the reason
