## MODIFIED Requirements

### Requirement: Settings page
The Settings page SHALL offer the raw BLE dump switch, show the log folder path as text, and show the app version. An Updates section SHALL offer the two update switches with accessible names and say what the check sends. Its About section SHALL also show a link labelled with the repository address, `github.com/petrjancar/OpenBikeClick`, that opens https://github.com/petrjancar/OpenBikeClick in the default browser. The link SHALL be reachable with the keyboard and have an accessible name.

#### Scenario: Settings page opened
- **WHEN** the user opens the Settings page
- **THEN** it shows the raw BLE dump switch in its saved state, the log folder path, the two update switches in their saved states, the app version and the repository link

#### Scenario: Repository link opened
- **WHEN** the user clicks the repository link, or moves the focus to it with Tab and presses Enter
- **THEN** https://github.com/petrjancar/OpenBikeClick opens in the default browser, and the app stays on the Settings page
