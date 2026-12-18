# button-input Specification

## Purpose

Turns the messages a right-hand Zwift Click V2 sends into press and release events with the fixed button assignment, so that every physical press becomes exactly one shift: none lost, none duplicated, none repeated while a button is held.

## Requirements

### Requirement: Button state decoding
The system SHALL decode the controller's button-state messages into the set of buttons currently pressed, following the verified Click V2 protocol. Messages that are not button-state messages, such as battery or status messages, SHALL produce no button state.

#### Scenario: All buttons released
- **WHEN** a button-state message reports no button pressed
- **THEN** the decoded state contains no pressed buttons

#### Scenario: One button pressed
- **WHEN** a button-state message reports Y pressed
- **THEN** the decoded state contains exactly Y

#### Scenario: Status message
- **WHEN** the controller sends a battery or status message
- **THEN** no button state is produced

### Requirement: Malformed messages are ignored
The system SHALL ignore a message it cannot decode, without producing a button event and without stopping, and SHALL log it as hex.

#### Scenario: Truncated button message
- **WHEN** a button-state message is cut short or has an unknown layout
- **THEN** no button event is produced, the bytes are logged, and later valid messages are still decoded

### Requirement: Press on the down edge
The system SHALL emit a press event when a button changes from released to pressed, and a release event when it changes from pressed to released (FR-1). Each event SHALL carry the time the message was received.

#### Scenario: Press and release
- **WHEN** the controller reports Y pressed and then Y released
- **THEN** the system emits one press event for Y followed by one release event for Y, each with its receive time

### Requirement: No repeat while held
A repeated message that reports an unchanged button state SHALL produce no event, so holding a button yields exactly one press (FR-2).

#### Scenario: Hold a button for 3 seconds
- **WHEN** Y is held for 3 seconds and the controller repeats the same button-state message during that time
- **THEN** the system emits exactly one press event and, on release, exactly one release event for Y (test scenario 4)

### Requirement: Rapid presses are neither lost nor duplicated
Every change of button state SHALL produce its events, without debouncing away legitimate fast presses (FR-5).

#### Scenario: 100 rapid presses
- **WHEN** the controller reports 100 alternating pressed and released states for B in quick succession
- **THEN** the system emits exactly 100 press events and 100 release events for B (AC-4)

#### Scenario: Two buttons change in one message
- **WHEN** one button-state message reports both Y and B newly pressed
- **THEN** the system emits a press event for Y and a press event for B

### Requirement: Fixed button assignment
For the right-hand Click V2, Y SHALL map to shift up, B to shift down, Z to steer left and A to steer right. + SHALL map to no action.

#### Scenario: Shift buttons
- **WHEN** Y is pressed, and later B is pressed
- **THEN** the first press maps to shift up and the second to shift down (test scenario 1)

#### Scenario: Steering buttons
- **WHEN** Z is pressed, and later A is pressed
- **THEN** the first press maps to steer left and the second to steer right

#### Scenario: Other buttons
- **WHEN** + is pressed on the right-hand Click V2
- **THEN** the press maps to no action and nothing is sent (test scenario 2)
