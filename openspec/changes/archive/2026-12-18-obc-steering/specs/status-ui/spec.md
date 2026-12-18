## MODIFIED Requirements

### Requirement: Live log on the Status page
The Status page SHALL show the live log, newest first, with time, event, details and, for each button message sent, its latency (FR-23). An event SHALL name the button and its action, such as "Y pressed → shift up" or "Z pressed → steer left". A press dropped because no client is connected SHALL read "Dropped: MyWhoosh not connected".

#### Scenario: Shift shown with latency
- **WHEN** the rider presses Y with MyWhoosh connected
- **THEN** the log shows "Y pressed → shift up", "Sent" and the latency in milliseconds

#### Scenario: Steering shown with latency
- **WHEN** the rider presses and releases A with MyWhoosh connected
- **THEN** the log shows "A pressed → steer right" and "A released → steer right", each with "Sent" and the latency in milliseconds

#### Scenario: Press without MyWhoosh
- **WHEN** the rider presses B with no client connected
- **THEN** the log shows the press with "Dropped: MyWhoosh not connected" (test scenario 5)

### Requirement: MyWhoosh card
The Status page SHALL show whether a client is connected or the app is waiting for MyWhoosh, the client's app ID and version once its App Info arrives, and the advertised name and the actual port (FR-23). When the App Info leaves out shifting or steering, the card SHALL show "Connected" in the caution tone, and say what is missing in place of the port line.

#### Scenario: MyWhoosh connected
- **WHEN** a client is connected and has sent App Info
- **THEN** the card shows "Connected", its app ID and version, and "Advertised as OpenBikeClick · port" with the actual port

#### Scenario: Waiting for MyWhoosh
- **WHEN** no client is connected
- **THEN** the card shows "Waiting for MyWhoosh" and the advertised name and port

#### Scenario: MyWhoosh without steering on the card
- **WHEN** a client is connected and its App Info does not list steer left or steer right
- **THEN** the card shows "Connected" in the caution tone, its app ID and version, and "Reported buttons do not include steer left or steer right"

#### Scenario: MyWhoosh without shift buttons on the card
- **WHEN** a client is connected and its App Info does not list shift up or shift down, but lists both steering buttons
- **THEN** the card shows "Connected" in the caution tone and "Reported buttons do not include shift up or shift down"

#### Scenario: MyWhoosh without shifting and steering on the card
- **WHEN** a client is connected and its App Info lists neither shift buttons nor steering buttons
- **THEN** the card shows "Connected" in the caution tone and "Reported buttons do not include shifting or steering"

### Requirement: Error and warning messages
Each error and warning SHALL be shown as a message bar at the top of the Status page, in the spec's exact words, until its cause is gone. Errors come before warnings. The messages are "No Bluetooth adapter found", "Bluetooth is off", the connect failure, "Controller handshake failed", "Port X is in use", "MyWhoosh did not report shift support" and "MyWhoosh did not report steering support".

#### Scenario: Bluetooth off
- **WHEN** Bluetooth is turned off
- **THEN** the message bar shows "Bluetooth is off" with a link that opens the Bluetooth page of Windows Settings

#### Scenario: Connect failed
- **WHEN** connecting to the controller fails
- **THEN** the message bar shows "Could not connect; make sure the controller is not paired in another app" with a "Try again" action

#### Scenario: Two messages at once
- **WHEN** Bluetooth is off and the preferred port was in use
- **THEN** both message bars are shown, "Bluetooth is off" first

#### Scenario: Cause gone
- **WHEN** Bluetooth is turned on again
- **THEN** the "Bluetooth is off" message bar disappears

#### Scenario: MyWhoosh without steering
- **WHEN** MyWhoosh connects with App Info that does not list steer left or steer right
- **THEN** the message bar shows "MyWhoosh did not report steering support" with "Steering is still sent.", until the client disconnects

#### Scenario: MyWhoosh without shifting and steering
- **WHEN** MyWhoosh connects with App Info that lists neither the shift buttons nor the steering buttons
- **THEN** two message bars show, "MyWhoosh did not report shift support" first and "MyWhoosh did not report steering support" second
