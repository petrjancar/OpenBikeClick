## MODIFIED Requirements

### Requirement: Icon in the notification area
While "Keep running when the window is closed" is on, the app SHALL show one icon in the Windows notification area, with the app's own icon and the tooltip "OpenBikeClick", whether the window is open or hidden. While the switch is off, it SHALL show none. A change of the switch SHALL take effect at once. The icon SHALL be gone when the app has quit.

#### Scenario: Switched on
- **WHEN** the user turns on "Keep running when the window is closed"
- **THEN** the icon appears in the notification area, and the window stays open

#### Scenario: Switched off
- **WHEN** the user turns the switch off
- **THEN** the icon disappears, and closing the window quits the app

#### Scenario: App started with the switch on
- **WHEN** the user starts the app with the switch saved as on
- **THEN** the window opens and the icon is in the notification area

#### Scenario: Taskbar restarted
- **WHEN** Windows Explorer restarts while the switch is on
- **THEN** the icon appears again without any user action
