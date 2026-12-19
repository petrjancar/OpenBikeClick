# connection-recovery Specification

## Purpose

Keeps the controller link and the OBC server working without user action: after the controller sleeps or drops, on startup with the remembered controller, after Windows resumes, and when Bluetooth goes away and comes back.

## Requirements

### Requirement: Reconnect after a controller drop
When the link to the selected controller drops for any reason other than the user disconnecting it, the system SHALL start reconnecting at once and keep trying, with no user action and no limit on attempts, until the link is back or the user selects or forgets a controller (FR-10).

#### Scenario: Controller goes to sleep
- **WHEN** the connected controller drops the link after a minute without a press
- **THEN** the system reports the controller as asleep and waits for it to advertise again, without user action

#### Scenario: Controller out of range for a long time
- **WHEN** the controller does not advertise for several minutes after a drop
- **THEN** the system is still waiting for it and reconnects when it advertises again

#### Scenario: User forgets the controller
- **WHEN** the user forgets the controller while the system is waiting for it
- **THEN** the system stops reconnecting

### Requirement: Recovery within 5 seconds of waking
When the selected controller advertises again after a drop, the system SHALL connect, complete the handshake and deliver button presses within 5 s of the first advertisement (FR-10, AC-5). The system SHALL ask the controller for its fastest connection interval on every connect.

#### Scenario: Controller wakes up
- **WHEN** the controller is asleep and the rider presses a button on it
- **THEN** the log shows the controller connected and ready within 5 s of its first advertisement, and the next press shifts (test scenario 6)

### Requirement: Waking press is not replayed
The press that wakes a sleeping controller SHALL NOT be sent as a shift later: it is lost, and the log SHALL record that the controller woke up. The system SHALL NOT keep the controller awake by resetting it.

#### Scenario: Press that wakes the controller
- **WHEN** the rider presses B on a sleeping controller and the link comes back
- **THEN** no shift is sent for that press, and the log records that the controller was woken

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

### Requirement: Restart after Windows resumes
After Windows resumes from sleep, the system SHALL close the controller link and the OBC server and advertisement, and start both again from scratch. Both links SHALL be working within 5 s of resume when the controller is awake (FR-20, AC-6).

#### Scenario: PC sleeps during a session
- **WHEN** Windows goes to sleep with the controller and a client connected, and then resumes
- **THEN** the OBC server is listening and advertised again, the client can reconnect, and the controller link is back within 5 s of resume once the controller advertises (test scenario 7)

#### Scenario: Suspend closes the links
- **WHEN** Windows reports that it is going to sleep
- **THEN** the system closes the controller link and stops the OBC server before sleeping

### Requirement: No Bluetooth adapter
When the PC has no Bluetooth LE adapter, the system SHALL report "No Bluetooth adapter found" and SHALL NOT try to scan or connect. The OBC server SHALL still run.

#### Scenario: PC without Bluetooth
- **WHEN** the app starts on a PC with no Bluetooth adapter
- **THEN** the system reports "No Bluetooth adapter found" and the OBC server is advertised

### Requirement: Bluetooth turned off and on
When the Bluetooth radio is off, the system SHALL report "Bluetooth is off" and stop trying to connect. When the radio is turned on again, it SHALL clear the message and reconnect to the selected controller without user action.

#### Scenario: Bluetooth off and on
- **WHEN** the user turns Bluetooth off while the controller is connected, and turns it on again
- **THEN** the system reports "Bluetooth is off", then clears the message and reconnects to the controller without user action (test scenario 9)

### Requirement: Client and app start order
The OBC server SHALL run independently of the controller link, so MyWhoosh can connect before or after the controller and before or after the app starts.

#### Scenario: App before MyWhoosh
- **WHEN** the app starts first and MyWhoosh starts later
- **THEN** MyWhoosh connects and shifts work (test scenario 10)

#### Scenario: MyWhoosh before the app
- **WHEN** MyWhoosh is running and the app starts later
- **THEN** MyWhoosh connects to the app and shifts work (test scenario 10)
