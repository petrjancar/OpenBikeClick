# controller-connection Specification

## Purpose

Finds Zwift controllers over Bluetooth LE without Windows pairing, identifies the supported right-hand Zwift Click V2, connects to it, performs the handshake it needs and records its raw traffic, so that button messages reach the app and can be diagnosed.

## Requirements

### Requirement: Discovery without pairing
The system SHALL discover advertising Zwift controllers from their Bluetooth LE advertisements without requiring the controller to be paired in Windows (FR-6). Each discovered controller SHALL be reported with its Bluetooth address, model, side and signal strength.

#### Scenario: Unpaired controller is found
- **WHEN** a right-hand Click V2 that has never been paired with Windows advertises in range during a scan
- **THEN** the system reports it with its address, the model "Click V2" and the side "right"

#### Scenario: Non-Zwift devices are ignored
- **WHEN** a Bluetooth LE device without Zwift manufacturer data advertises during a scan
- **THEN** the system does not report it

### Requirement: Model and side identification
The system SHALL identify a controller's model and side from its advertisement data and SHALL mark only the right-hand Click V2 as supported (FR-7). The left-hand Click V2, Click V1, Zwift Play and Zwift Ride SHALL be identified but marked as not supported.

#### Scenario: Right-hand Click V2 is supported
- **WHEN** the advertisement identifies a right-hand Click V2
- **THEN** the controller is marked as supported

#### Scenario: Left-hand Click V2 is not offered
- **WHEN** the advertisement identifies a left-hand Click V2
- **THEN** the controller is identified as a left-hand Click V2 and marked as not supported (test scenario 3)

#### Scenario: Other Zwift controllers are not supported
- **WHEN** the advertisement identifies a Click V1, a Zwift Play unit or a Zwift Ride unit
- **THEN** the controller is identified by model and marked as not supported

### Requirement: One controller at a time
The system SHALL hold at most one controller connection at a time. Connecting to another controller SHALL disconnect the current one first (FR-8).

#### Scenario: Switching controllers
- **WHEN** a controller is connected and the user connects to a different controller
- **THEN** the first controller is disconnected before the second connection is made

### Requirement: Connection and handshake
After connecting to a supported controller, the system SHALL subscribe to the controller's message notifications and perform the handshake the controller needs, so that it starts sending button messages. The handshake SHALL be reported as failed when the controller does not answer as expected within 5 seconds.

#### Scenario: Successful handshake
- **WHEN** the system connects to a right-hand Click V2 that is not connected to any other app
- **THEN** the handshake completes and a button press on the controller produces a button message

#### Scenario: Handshake without a valid answer
- **WHEN** the controller does not answer the handshake as expected within 5 seconds
- **THEN** the system reports "Controller handshake failed" and logs the bytes it received as hex

### Requirement: Connection failure hint
When connecting or discovering the controller's services fails, the system SHALL report the failure with the hint that the controller may be connected to another app, because the controller accepts only one central connection (FR-13).

#### Scenario: Controller held by another app
- **WHEN** the connection or service discovery fails
- **THEN** the system reports "Could not connect; make sure the controller is not paired in another app"

### Requirement: Disconnect reporting
The system SHALL detect and report when the connected controller's link drops, with a timestamp. Reconnecting after a drop is covered by the connection-recovery capability.

#### Scenario: Controller goes to sleep
- **WHEN** the connected controller stops responding or drops the link
- **THEN** the system reports the controller as disconnected with the time it was detected

### Requirement: Battery level
The system SHALL read the controller's battery level when the controller exposes it, and report it as a percentage; otherwise it SHALL report the battery level as unknown (FR-12).

#### Scenario: Battery level available
- **WHEN** a connected controller exposes its battery level
- **THEN** the system reports the battery level as a percentage from 0 to 100

#### Scenario: Battery level not available
- **WHEN** a connected controller does not expose its battery level
- **THEN** the system reports the battery level as unknown

### Requirement: Safe controller writes
The system SHALL write to the controller only on its command channel and only the commands documented in the verified protocol description. It SHALL never write to firmware-update services or characteristics.

#### Scenario: Firmware-update service present
- **WHEN** a connected controller exposes a firmware-update service
- **THEN** the system lists it but never writes to it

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
