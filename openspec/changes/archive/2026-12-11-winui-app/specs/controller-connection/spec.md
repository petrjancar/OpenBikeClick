# Spec Delta

## MODIFIED Requirements

### Requirement: Disconnect reporting
The system SHALL detect and report when the connected controller's link drops, with a timestamp. Reconnecting after a drop is covered by the connection-recovery capability.

#### Scenario: Controller goes to sleep
- **WHEN** the connected controller stops responding or drops the link
- **THEN** the system reports the controller as disconnected with the time it was detected

### Requirement: Raw BLE dump
When the raw dump setting is on, the system SHALL log every received notification and indication as hex with its timestamp and characteristic UUID, and every write it sends. ClickProbe writes these lines to the console and to a capture file; the app writes them to its log file.

#### Scenario: Dump of a button press
- **WHEN** the raw dump setting is on and a button on the controller is pressed and released
- **THEN** each notification received is logged with timestamp, characteristic UUID and hex bytes, and the same lines are written to the capture file

#### Scenario: Dump in the app
- **WHEN** the raw dump switch is on in the app and a button on the controller is pressed
- **THEN** the app's log file records each notification with timestamp, characteristic UUID and hex bytes

#### Scenario: Dump off
- **WHEN** the raw dump setting is off
- **THEN** no raw notification bytes are logged
