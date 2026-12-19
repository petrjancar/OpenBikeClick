## MODIFIED Requirements

### Requirement: Running app
When the app is running, the installer and the uninstaller SHALL ask the user to close it and SHALL change nothing until it is closed or the user cancels. They SHALL NOT close the app themselves, because a ride may be in progress. The question SHALL say how to quit the app when its window is closed and only its icon next to the clock is left.

#### Scenario: Upgrade during a ride
- **WHEN** the user runs the installer while the app is running
- **THEN** the installer asks the user to close OpenBikeClick, and the running app keeps working

#### Scenario: Cancelled
- **WHEN** the user cancels at that question
- **THEN** the installed version is unchanged

#### Scenario: App running without its window
- **WHEN** the user runs the installer or the uninstaller while the app runs with its window hidden
- **THEN** the question says to right-click the icon next to the clock and choose Quit, and after that the user can continue
