## MODIFIED Requirements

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

### Requirement: App Info handling
The server SHALL read the App Info message (`0x04`) from the client and keep the client's app ID, version and supported buttons for that connection only. When the client lists supported buttons and shift up (`0x01`) or shift down (`0x02`) is missing, the server SHALL warn "MyWhoosh did not report shift support" (FR-17). When the client lists supported buttons and steer left (`0x18`) or steer right (`0x19`) is missing, the server SHALL warn "MyWhoosh did not report steering support", and the log SHALL record "App Info without steering buttons" with the reported button IDs. Without App Info, or with a button count of 0, all buttons count as supported. A missing button is still sent.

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
