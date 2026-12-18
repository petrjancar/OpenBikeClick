## MODIFIED Requirements

### Requirement: Reconnect to the remembered controller on startup
On startup, when a controller is remembered in the settings and its "Connect when the app starts" box is ticked, the system SHALL connect to it automatically with no user action (FR-9, AC-7). When the box is cleared, the system SHALL NOT connect until the user asks; from then on it keeps the controller connected as after an automatic connect. When none is remembered, it SHALL wait for the user to choose one.

#### Scenario: Remembered controller
- **WHEN** the app starts with a remembered right-hand Click V2 and the rider presses a button on it
- **THEN** the controller is connected and shifts work with no click in the app

#### Scenario: No remembered controller
- **WHEN** the app starts with no remembered controller
- **THEN** the system does not connect to any controller and reports that no controller is chosen

#### Scenario: Remembered controller with manual connect
- **WHEN** the app starts with a remembered right-hand Click V2 whose "Connect when the app starts" box is cleared, and the rider presses a button on it
- **THEN** the system does not connect to it and reports that it waits for the user to connect

#### Scenario: Manual connect, then the controller sleeps
- **WHEN** the rider has connected the controller by hand, and it then drops the link after a minute without a press
- **THEN** the system reports the controller as asleep and reconnects when it advertises again, without user action

#### Scenario: Windows resumes before the first connect
- **WHEN** the app waits for a manual connect, and Windows goes to sleep and resumes
- **THEN** the OBC server is advertised again and the system still waits for the user to connect the controller

#### Scenario: Bluetooth comes back before the first connect
- **WHEN** the app waits for a manual connect, and the user turns Bluetooth off and on again
- **THEN** the system reports "Bluetooth is off", then clears the message and still waits for the user to connect the controller
