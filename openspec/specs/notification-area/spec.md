# notification-area Specification

## Purpose
Lets the app keep running without its window: an icon in the Windows notification area, next to the clock, opens the window again and quits the app.

## Requirements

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

### Requirement: Closing the window hides it
While the icon is shown, closing the window SHALL hide it, also from the taskbar and Alt+Tab, and SHALL leave the controller link, the OBC server and the log running. When the switch is on but Windows could not show the icon, closing the window SHALL quit the app.

#### Scenario: Window closed during a ride
- **WHEN** the switch is on, the controller and MyWhoosh are connected, and the user closes the window
- **THEN** the window disappears, the icon stays, and presses on the controller still shift and steer in MyWhoosh

#### Scenario: Icon not available
- **WHEN** the switch is on, Windows refused the icon, and the user closes the window
- **THEN** the app quits

### Requirement: Opening the window from the icon
A left click on the icon, or Open in its menu, SHALL show the window, restore it when it is minimized, and bring it to the front. It SHALL show the page that was open before, with the current state and the log entries made while it was hidden.

#### Scenario: Left click while hidden
- **WHEN** the window is hidden and the user clicks the icon with the left button
- **THEN** the window opens in front of the other windows, and the log includes the presses made while it was hidden

#### Scenario: Left click while the window is open
- **WHEN** the window is minimized or behind another window and the user clicks the icon with the left button
- **THEN** the window is restored and comes to the front

### Requirement: Menu of the icon
A right click on the icon SHALL show a menu with Open and Quit, in this order. Quit SHALL stop the controller link, withdraw the advertisement, stop the OBC server and end the process, as closing the window does while the switch is off. Choosing nothing SHALL change nothing. The icon and its menu SHALL be usable with the keyboard.

#### Scenario: Quit
- **WHEN** the user right-clicks the icon and chooses Quit while the controller and MyWhoosh are connected
- **THEN** the icon disappears, the process ends, and MyWhoosh sees the connection closed

#### Scenario: Menu dismissed
- **WHEN** the menu is open and the user clicks elsewhere or presses Esc
- **THEN** the menu closes and the app keeps running

#### Scenario: Keyboard
- **WHEN** the user moves to the icon with Windows+B and the arrow keys and presses Enter, or opens its menu with the context menu key
- **THEN** Enter opens the window, and the menu's items can be chosen with the arrow keys and Enter
