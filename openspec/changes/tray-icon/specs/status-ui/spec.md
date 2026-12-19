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

### Requirement: Settings page
The Settings page SHALL start with a General section with the switch "Keep running when the window is closed", which has an accessible name and says that the app then runs as an icon next to the clock and how to quit it. The page SHALL offer the raw BLE dump switch, show the log folder path as text, and show the app version. An Updates section SHALL offer the two update switches with accessible names and say what the check sends. Its About section SHALL also show a link labelled with the repository address, `github.com/petrjancar/OpenBikeClick`, that opens https://github.com/petrjancar/OpenBikeClick in the default browser. The link SHALL be reachable with the keyboard and have an accessible name.

#### Scenario: Settings page opened
- **WHEN** the user opens the Settings page
- **THEN** it shows "Keep running when the window is closed" and the raw BLE dump switch in their saved states, the log folder path, the two update switches in their saved states, the app version and the repository link

#### Scenario: Repository link opened
- **WHEN** the user clicks the repository link, or moves the focus to it with Tab and presses Enter
- **THEN** https://github.com/petrjancar/OpenBikeClick opens in the default browser, and the app stays on the Settings page
