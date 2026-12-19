## MODIFIED Requirements

### Requirement: General section on the Settings page
The Settings page SHALL start with a General section with the switches "Keep running when the window is closed" and "Start with Windows", in this order. Both SHALL have accessible names. The section SHALL say that the app keeps running in the notification area, and that it starts when the user signs in.

#### Scenario: General section shown
- **WHEN** the user opens the Settings page
- **THEN** the General section is the first one and shows "Keep running when the window is closed" in its saved state and "Start with Windows" as Windows has it

### Requirement: Settings page
The Settings page SHALL offer the raw BLE dump switch, show the log folder path as text, and show the app version. An Updates section SHALL offer the two update switches with accessible names. Its About section SHALL also show a link labelled with the repository address, `github.com/petrjancar/OpenBikeClick`, that opens https://github.com/petrjancar/OpenBikeClick in the default browser. The link SHALL be reachable with the keyboard and have an accessible name.

#### Scenario: Settings page opened
- **WHEN** the user opens the Settings page
- **THEN** it shows the raw BLE dump switch in its saved state, the log folder path, the two update switches in their saved states, the app version and the repository link

#### Scenario: Repository link opened
- **WHEN** the user clicks the repository link, or moves the focus to it with Tab and presses Enter
- **THEN** https://github.com/petrjancar/OpenBikeClick opens in the default browser, and the app stays on the Settings page
