# Spec Delta

## MODIFIED Requirements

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
