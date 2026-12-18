# obc-server Specification

## Purpose

Plays the OpenBikeControl device role for MyWhoosh: advertises the app over mDNS, accepts the trainer app over TCP, and forwards every shift press of the right-hand Click V2 to it exactly once, with a test client that stands in for MyWhoosh during development.

## Requirements

### Requirement: mDNS advertisement
The system SHALL advertise its OBC server as service type `_openbikecontrol._tcp.local.` with the server's actual TCP port and the TXT records `version=1`, `id`, `name=OpenBikeClick`, `service-uuids`, `manufacturer` and `model` (FR-14).

#### Scenario: Server starts
- **WHEN** the OBC server starts listening
- **THEN** the service is advertised with the port it listens on and all six TXT records, with `name` equal to "OpenBikeClick"

#### Scenario: Server stops
- **WHEN** the OBC server stops
- **THEN** the advertisement is withdrawn

### Requirement: Stable device id
The TXT record `id` SHALL be the same on every run on the same PC, without any setting to configure, and SHALL not reveal a hardware address or other personal data (FR-14).

#### Scenario: Restart
- **WHEN** the app is started twice on the same PC
- **THEN** both runs advertise the same `id`

### Requirement: Listening on the local network
The server SHALL accept TCP connections on every local network interface, not only on loopback (FR-15). When its preferred port is in use, it SHALL listen on a free port instead, advertise that port, and report that the preferred port was in use.

#### Scenario: Preferred port free
- **WHEN** the server starts and its preferred port is free
- **THEN** it listens on the preferred port on all interfaces

#### Scenario: Preferred port in use
- **WHEN** the server starts and another program holds the preferred port
- **THEN** it listens on another free port, advertises that port, and reports "Port X is in use" with X the preferred port

### Requirement: One client at a time
The server SHALL serve one client at a time. A new client connection SHALL replace the current one, which is closed (FR-16).

#### Scenario: Trainer app restarts
- **WHEN** a client is connected and a second client connects
- **THEN** the first connection is closed, and every later message goes to the second client only (test scenario 8)

### Requirement: Server survives client disconnects
The server SHALL keep listening and advertising after a client disconnects, closes the connection uncleanly or stops responding, and SHALL accept the next client (FR-19).

#### Scenario: Client goes away
- **WHEN** the connected client disconnects
- **THEN** the server reports that no client is connected and accepts the next connection

#### Scenario: Dead connection
- **WHEN** the connection to the client fails without being closed, shown by a failed write or a keep-alive timeout
- **THEN** the server treats the client as disconnected and accepts the next connection

### Requirement: Button state messages
Each press of an assigned button SHALL be sent as an OBC button-state message with that action's button ID and value `0x01`, and its release with value `0x00`. Shift up is button ID `0x01`, shift down `0x02`, steer left `0x18` and steer right `0x19`. Each message SHALL carry exactly one button and be written to the connection on its own (FR-3). A held button SHALL produce one press message and, when released, one release message.

#### Scenario: Shift up
- **WHEN** Y is pressed and then released with a client connected
- **THEN** the client receives `01 01 01` and then `01 01 00` (test scenario 1)

#### Scenario: Shift down
- **WHEN** B is pressed and then released with a client connected
- **THEN** the client receives `01 02 01` and then `01 02 00`

#### Scenario: Steer left while held
- **WHEN** Z is held for 3 seconds and then released with a client connected
- **THEN** the client receives `01 18 01` when Z is pressed and `01 18 00` when it is released, and nothing in between

#### Scenario: Steer right
- **WHEN** A is pressed and then released with a client connected
- **THEN** the client receives `01 19 01` and then `01 19 00`

#### Scenario: Ignored buttons
- **WHEN** + is pressed and released
- **THEN** the client receives no button-state message (test scenario 2)

### Requirement: Presses without a client are dropped
A press or release that happens while no client is connected SHALL be dropped and logged, never queued. A release SHALL be sent only to a client that received the matching press (FR-4).

#### Scenario: No client
- **WHEN** B is pressed and released with no client connected, and a client connects afterwards
- **THEN** the client receives no button-state message for those presses, and the log records them as dropped (test scenario 5)

#### Scenario: Client connects while a button is held
- **WHEN** Y is pressed, a client then connects, and Y is released
- **THEN** the client receives no release for Y

### Requirement: Every reported press reaches the client exactly once
Every press and release reported by the controller SHALL reach the connected client exactly once and in order, without debouncing, cooldown or coalescing of rapid presses (FR-5).

#### Scenario: 100 rapid presses
- **WHEN** the controller reports 100 alternating pressed and released states of B while a client is connected
- **THEN** the client receives 100 press messages and 100 release messages for shift down, in alternating order, with none lost and none duplicated (AC-4, deviation D-5)

### Requirement: Processing latency is measured
For each forwarded button event, the system SHALL measure the time from the receipt of the controller notification to the completion of the TCP write, and report it with the event (AC-2).

#### Scenario: Latency reported
- **WHEN** a press is forwarded to the client
- **THEN** the event is reported with its processing latency in milliseconds

### Requirement: App Info handling
The server SHALL read the App Info message (`0x04`) and keep the client's app ID, version and supported buttons for that connection only. If the list leaves out shift up (`0x01`) or shift down (`0x02`), it SHALL warn "MyWhoosh did not report shift support" (FR-17); if it leaves out steer left (`0x18`) or steer right (`0x19`), it SHALL warn "MyWhoosh did not report steering support". Without App Info, or with an empty list, all buttons count as supported. A missing button is still sent.

#### Scenario: App supports shifting
- **WHEN** the client sends App Info listing buttons `0x01` and `0x02`
- **THEN** the server reports the client's app ID and version and gives no shift warning

#### Scenario: App lacks shift buttons
- **WHEN** the client sends App Info listing buttons that include neither `0x01` nor `0x02`
- **THEN** the server warns "MyWhoosh did not report shift support"

#### Scenario: App supports steering
- **WHEN** the client sends App Info listing `0x01`, `0x02`, `0x18` and `0x19`
- **THEN** the server gives no warning

#### Scenario: App lacks steering buttons
- **WHEN** the client sends App Info listing `0x01`, `0x02` and `0x18` but not `0x19`
- **THEN** the server warns "MyWhoosh did not report steering support", the log records "App Info without steering buttons" with the listed IDs, and a press of A is still sent

#### Scenario: No App Info
- **WHEN** a client connects and sends no App Info
- **THEN** the server forwards shifts and steering to it as usual and gives no warning

#### Scenario: App Info belongs to its connection
- **WHEN** a client that sent App Info disconnects and a new client connects
- **THEN** the server reports no app ID until the new client sends its own App Info

### Requirement: Unknown and unsupported client messages
The server SHALL ignore haptic feedback messages (`0x03`) and keep-alive bytes (`0x00`, one byte each, which MyWhoosh 5.7.0 sends every 4 s). It SHALL log an unknown message type or a malformed App Info as hex and keep the connection open.

#### Scenario: Haptic request
- **WHEN** the client sends a haptic feedback message
- **THEN** nothing is sent in response and the connection stays open

#### Scenario: Keep-alive
- **WHEN** the client sends a single `00` byte
- **THEN** no warning is logged, the connection stays open, and a later App Info is still read

#### Scenario: Unknown message type
- **WHEN** the client sends bytes that start with an unknown message type
- **THEN** the bytes are logged as hex, the connection stays open, and a later valid App Info is still read

### Requirement: Device Status
The server SHALL send Device Status (`0x02`) with the controller's battery level (`0xFF` when unknown) and whether the controller is connected and ready. It SHALL send it when a client connects, whenever either value changes, and every 30 s (FR-18).

#### Scenario: Client connects
- **WHEN** a client connects while the controller is ready with 90 % battery
- **THEN** the client receives `02 5A 01`

#### Scenario: Controller disconnects
- **WHEN** the controller link drops while a client is connected
- **THEN** the client receives a Device Status with the connected byte `00`

#### Scenario: Periodic status
- **WHEN** a client stays connected for 30 s with no change
- **THEN** it receives another Device Status

### Requirement: Development test client
A console test client SHALL stand in for MyWhoosh. It SHALL:
- discover the server through mDNS, or connect to a given host and port;
- send App Info;
- print every message with a timestamp;
- count press/release pairs per button, reporting presses without a release and releases without a press;
- reconnect when the connection drops.

#### Scenario: Count presses
- **WHEN** the test client receives 100 press and 100 release messages for shift down
- **THEN** it reports 100 complete pairs for shift down and no anomalies

#### Scenario: Server restart
- **WHEN** the server stops and starts again while the test client runs
- **THEN** the test client reconnects without user action and keeps counting
