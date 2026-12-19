## ADDED Requirements

### Requirement: General section on the Settings page
The Settings page SHALL start with a General section with the switch "Keep running when the window is closed". The switch SHALL have an accessible name, and the section SHALL say that the app then runs as an icon next to the clock and how to quit it.

#### Scenario: General section shown
- **WHEN** the user opens the Settings page
- **THEN** the General section is the first one and shows "Keep running when the window is closed" in its saved state

## MODIFIED Requirements

### Requirement: Closing the window exits the app
While "Keep running when the window is closed" is off, which is the default, closing the window SHALL stop the controller link, withdraw the advertisement, stop the OBC server and end the process (FR-22). While it is on, closing the window hides it, as the `notification-area` capability describes.

#### Scenario: Window closed
- **WHEN** "Keep running when the window is closed" is off and the user closes the window while the controller and MyWhoosh are connected
- **THEN** the process ends, and MyWhoosh sees the connection closed

### Requirement: Single instance
Only one instance of the app SHALL run. A second launch SHALL bring the first window to the front, also when it is hidden, and exit without starting a second server (FR-21).

#### Scenario: Second launch
- **WHEN** the app is running and the user starts it again
- **THEN** the first window is activated and no second process keeps running (test scenario 11)

#### Scenario: Second launch while the window is hidden
- **WHEN** the app runs with its window hidden and the user starts it again from the Start menu
- **THEN** the hidden window opens in front, and no second process keeps running
