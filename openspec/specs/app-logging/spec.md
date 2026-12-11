# app-logging Specification

## Purpose

Records what the app does (connections, clients, App Info, button events and their latency, and optionally raw traffic) in a rolling file and in the window, so problems with the controller, MyWhoosh or a firmware change can be diagnosed afterwards.

## Requirements

### Requirement: Rolling log file
The system SHALL write its log to a file in `%LocalAppData%\OpenBikeClick\logs\`, start a new file each day, and delete log files older than 7 days.

#### Scenario: Old files removed
- **WHEN** the app starts and the log folder holds files from 8 and from 3 days ago
- **THEN** the file from 8 days ago is deleted and the file from 3 days ago is kept

#### Scenario: New day
- **WHEN** the app keeps running past midnight
- **THEN** entries after midnight go to a new file named for the new day

### Requirement: Events that are logged
The system SHALL log, with timestamps: every controller connection state change; every OBC client connect and disconnect with its reason; the content of every App Info message; every Bluetooth adapter change; and every button event.

#### Scenario: Client connects with App Info
- **WHEN** MyWhoosh connects and sends App Info
- **THEN** the log records the client connecting and the App Info's app ID, version and button IDs

### Requirement: Latency per button event
For every button message sent to the client, the system SHALL log the time from receiving the controller's notification to completing the TCP send. A press that is dropped SHALL be logged with the reason instead.

#### Scenario: Shift sent
- **WHEN** the rider presses Y with MyWhoosh connected
- **THEN** the log records the press and the release, each with its latency in milliseconds

#### Scenario: Shift dropped
- **WHEN** the rider presses B with no client connected
- **THEN** the log records the press as dropped with the reason "MyWhoosh not connected"

### Requirement: Raw dump and protocol traffic
With the raw dump switch on, every controller notification SHALL be logged as hex with its characteristic UUID. Every OBC message sent and received SHALL be logged as hex at debug level, which goes to the file only.

#### Scenario: Raw dump on
- **WHEN** the raw dump switch is on and the rider presses a button
- **THEN** the log file records each notification with its characteristic UUID and hex bytes

### Requirement: In-window log
The same events SHALL appear in the window's log, newest first, without debug-level entries. The window SHALL keep only the most recent entries, so a long ride does not use unbounded memory.

#### Scenario: Long ride
- **WHEN** the app runs for several hours with thousands of button events
- **THEN** the window shows the most recent entries and memory use stays bounded, while the file keeps every entry
