# status-ui Specification

## Purpose

The app's single window: it shows the controller and MyWhoosh state, the live log, every error and warning in plain words with the next step, the device list and the settings, following the design approved in milestone 3.

## Requirements

### Requirement: One window following the approved design
The app SHALL show one WinUI 3 window in native Fluent design with a Mica backdrop and English text, laid out as the design approved in milestone 3 and its later approved versions (`docs/ui-design/README.md`): a navigation pane with Status, Devices and Buttons, and Settings at the bottom (FR-22). Any deviation from that design SHALL need the developer's approval.

#### Scenario: App starts
- **WHEN** the app starts
- **THEN** one window opens on the Status page, with Status, Devices and Buttons in the navigation pane and Settings at its bottom

#### Scenario: Narrow window
- **WHEN** the user makes the window 640 pixels wide
- **THEN** the navigation pane shows icons only and the Controller and MyWhoosh cards stack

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

### Requirement: Controller card
The Status page SHALL show the controller's state: connected, connecting, asleep, not connected, waiting for a manual connect, no controller chosen, or unavailable. It SHALL also show its name and model, battery level and address when known (FR-23).

#### Scenario: Riding
- **WHEN** the controller is connected with 80 % battery
- **THEN** the card shows "Connected", "Zwift Click V2 · right unit", "Battery 80 %" and the address

#### Scenario: Controller asleep
- **WHEN** the controller dropped the link after being idle
- **THEN** the card shows "Asleep" and "Press any button on it to wake it."

#### Scenario: No controller chosen
- **WHEN** no controller is remembered
- **THEN** the card shows "No controller", "Choose your Zwift Click V2 (right unit) to start." and a "Choose controller" button that opens the Devices page

#### Scenario: Waiting for a manual connect
- **WHEN** the app has started with a remembered controller whose "Connect when the app starts" box is cleared, and the user has not connected it yet
- **THEN** the card shows "Not connected", "Zwift Click V2 · right unit", "Press Connect when you are ready to ride." and a "Connect" button

#### Scenario: Connect from the Status page
- **WHEN** the card waits for a manual connect and the user presses "Connect"
- **THEN** the card shows "Connecting…" and the controller is connected once it advertises

### Requirement: MyWhoosh card
The Status page SHALL show whether a client is connected or the app is waiting for MyWhoosh, the client's app ID and version once its App Info arrives, and the advertised name and the actual port (FR-23). When the App Info leaves out shifting or steering, the card SHALL show "Connected" in the caution tone, and say what is missing in place of the port line.

#### Scenario: MyWhoosh connected
- **WHEN** a client is connected and has sent App Info
- **THEN** the card shows "Connected", its app ID and version, and "Advertised as OpenBikeClick · port" with the actual port

#### Scenario: Waiting for MyWhoosh
- **WHEN** no client is connected
- **THEN** the card shows "Waiting for MyWhoosh" and the advertised name and port

#### Scenario: MyWhoosh without steering on the card
- **WHEN** a client is connected and its App Info does not list steer left or steer right
- **THEN** the card shows "Connected" in the caution tone, its app ID and version, and "Reported buttons do not include steer left or steer right"

#### Scenario: MyWhoosh without shift buttons on the card
- **WHEN** a client is connected and its App Info does not list shift up or shift down, but lists both steering buttons
- **THEN** the card shows "Connected" in the caution tone and "Reported buttons do not include shift up or shift down"

#### Scenario: MyWhoosh without shifting and steering on the card
- **WHEN** a client is connected and its App Info lists neither shift buttons nor steering buttons
- **THEN** the card shows "Connected" in the caution tone and "Reported buttons do not include shifting or steering"

### Requirement: Live log on the Status page
The Status page SHALL show the live log, newest first, with time, event, details and, for each button message sent, its latency (FR-23). An event SHALL name the button and its action, such as "Y pressed → shift up" or "Z pressed → steer left". A press dropped because no client is connected SHALL read "Dropped: MyWhoosh not connected".

#### Scenario: Shift shown with latency
- **WHEN** the rider presses Y with MyWhoosh connected
- **THEN** the log shows "Y pressed → shift up", "Sent" and the latency in milliseconds

#### Scenario: Steering shown with latency
- **WHEN** the rider presses and releases A with MyWhoosh connected
- **THEN** the log shows "A pressed → steer right" and "A released → steer right", each with "Sent" and the latency in milliseconds

#### Scenario: Press without MyWhoosh
- **WHEN** the rider presses B with no client connected
- **THEN** the log shows the press with "Dropped: MyWhoosh not connected" (test scenario 5)

### Requirement: Error and warning messages
Each error and warning SHALL be shown as a message bar at the top of the Status page, in the spec's exact words, until its cause is gone. Errors come before warnings. The messages are "No Bluetooth adapter found", "Bluetooth is off", the connect failure, "Controller handshake failed", "Port X is in use", "MyWhoosh did not report shift support" and "MyWhoosh did not report steering support".

#### Scenario: Bluetooth off
- **WHEN** Bluetooth is turned off
- **THEN** the message bar shows "Bluetooth is off" with a link that opens the Bluetooth page of Windows Settings

#### Scenario: Connect failed
- **WHEN** connecting to the controller fails
- **THEN** the message bar shows "Could not connect; make sure the controller is not paired in another app" with a "Try again" action

#### Scenario: Two messages at once
- **WHEN** Bluetooth is off and the preferred port was in use
- **THEN** both message bars are shown, "Bluetooth is off" first

#### Scenario: Cause gone
- **WHEN** Bluetooth is turned on again
- **THEN** the "Bluetooth is off" message bar disappears

#### Scenario: MyWhoosh without steering
- **WHEN** MyWhoosh connects with App Info that does not list steer left or steer right
- **THEN** the message bar shows "MyWhoosh did not report steering support" with "Steering is still sent.", until the client disconnects

#### Scenario: MyWhoosh without shifting and steering
- **WHEN** MyWhoosh connects with App Info that lists neither the shift buttons nor the steering buttons
- **THEN** two message bars show, "MyWhoosh did not report shift support" first and "MyWhoosh did not report steering support" second

### Requirement: Firewall hint
When the server has been advertising for 2 minutes without any client connecting, the Status page SHALL show the hint to check that Windows Firewall allows OpenBikeClick on private networks. The hint SHALL disappear when a client connects.

#### Scenario: No client after 2 minutes
- **WHEN** the server has advertised for 2 minutes and no client has connected
- **THEN** the hint "MyWhoosh has not connected yet. If MyWhoosh's search for OpenBikeControl devices doesn't find OpenBikeClick, check that Windows Firewall allows OpenBikeClick on private networks." is shown

#### Scenario: Client connects
- **WHEN** a client connects while the hint is shown
- **THEN** the hint disappears

### Requirement: Device list
The Devices page SHALL list the right-hand Click V2 units found by a scan, mark the remembered one, and offer Scan, Connect and Forget (FR-24). The remembered one SHALL also offer the check box "Connect when the app starts". It SHALL never list a left-hand Click V2 or another controller. It SHALL say that the controller must not be paired in another app (FR-13).

#### Scenario: Scan finds controllers
- **WHEN** the user scans and two right-hand Click V2 units advertise
- **THEN** both are listed with their addresses, the remembered one marked "Saved", each with a Connect action (test scenario 1)

#### Scenario: Left-hand unit present
- **WHEN** a left-hand Click V2 advertises during a scan
- **THEN** it is not listed (test scenario 3)

#### Scenario: Connect another controller
- **WHEN** the user connects a listed controller while another is connected
- **THEN** the first is disconnected, the new one is connected and remembered (FR-8)

#### Scenario: Nothing found
- **WHEN** a scan has found no right-hand Click V2
- **THEN** the page shows "No controllers found yet" and "Press any button on your Zwift Click V2 to wake it. It shows up here within a few seconds."

#### Scenario: Remembered controller's check box
- **WHEN** the Devices page lists the remembered controller
- **THEN** its card shows the check box "Connect when the app starts" with its saved value, and no other card shows it

#### Scenario: Remembered controller already connected
- **WHEN** the app is connecting or connected to the remembered controller
- **THEN** its Connect button stays visible and is disabled

#### Scenario: Remembered controller waiting for a manual connect
- **WHEN** the app waits for a manual connect and the user presses Connect on the remembered controller's card
- **THEN** the button is disabled, the card shows "Connecting…", and the controller is connected once it advertises

### Requirement: Settings page
The Settings page SHALL offer the raw BLE dump switch, show the log folder path as text, and show the app version. An Updates section SHALL offer the two update switches with accessible names. Its About section SHALL also show a link labelled with the repository address, `github.com/petrjancar/OpenBikeClick`, that opens https://github.com/petrjancar/OpenBikeClick in the default browser. The link SHALL be reachable with the keyboard and have an accessible name.

#### Scenario: Settings page opened
- **WHEN** the user opens the Settings page
- **THEN** it shows the raw BLE dump switch in its saved state, the log folder path, the two update switches in their saved states, the app version and the repository link

#### Scenario: Repository link opened
- **WHEN** the user clicks the repository link, or moves the focus to it with Tab and presses Enter
- **THEN** https://github.com/petrjancar/OpenBikeClick opens in the default browser, and the app stays on the Settings page

### Requirement: Title bar follows the theme
The window's caption buttons (minimize, maximize, close) SHALL use the colours of the app's current theme, light or dark, at rest, on hover and when pressed, and SHALL change with the theme while the app is open. They SHALL have the same height as the title bar, which the app draws itself.

#### Scenario: Dark mode
- **WHEN** Windows apps are in dark mode and the user points at the minimize button
- **THEN** the caption button symbols are light on the dark title bar, and the hover background is a dark-theme grey, not white

#### Scenario: Light mode
- **WHEN** Windows apps are in light mode
- **THEN** the caption buttons are drawn in light-theme colours, as before this change

#### Scenario: Mode switched while the app is open
- **WHEN** the user switches Windows from light to dark mode, or back, while the window is open
- **THEN** the caption buttons take the new theme's colours without restarting the app

#### Scenario: Button height
- **WHEN** the window is open in either theme
- **THEN** the hover background of each caption button fills the title bar from its top to its bottom edge

### Requirement: Open MyWhoosh button
The MyWhoosh card SHALL show an "Open MyWhoosh" button in every state. The button SHALL start MyWhoosh. It SHALL be enabled only when MyWhoosh from the Microsoft Store is installed for the current user and MyWhoosh is not running; otherwise it SHALL be disabled with the reason written next to it. When MyWhoosh cannot be opened, the Status page SHALL show a message bar until the next click, or until MyWhoosh runs or connects.

#### Scenario: MyWhoosh not running
- **WHEN** MyWhoosh is installed and not running, and the rider clicks "Open MyWhoosh"
- **THEN** MyWhoosh starts, and OpenBikeClick keeps running and waiting for it

#### Scenario: Two quick clicks
- **WHEN** the rider clicks "Open MyWhoosh" twice in a row
- **THEN** only one MyWhoosh starts

#### Scenario: MyWhoosh running
- **WHEN** MyWhoosh is started, from OpenBikeClick or in another way, and its window comes to the front
- **THEN** the button is disabled, whether MyWhoosh is connected or not, and the card shows "MyWhoosh is running." next to it

#### Scenario: MyWhoosh closed
- **WHEN** the rider closes MyWhoosh
- **THEN** the button is enabled as soon as MyWhoosh has ended and the text next to it disappears

#### Scenario: MyWhoosh not installed
- **WHEN** the Microsoft Store version of MyWhoosh is not installed for the current user and no MyWhoosh is running
- **THEN** the button is disabled and the card shows "MyWhoosh is not installed." next to it

#### Scenario: MyWhoosh installed while the app runs
- **WHEN** the rider installs MyWhoosh and returns to the OpenBikeClick window
- **THEN** the button becomes enabled and the text next to it disappears, without restarting the app

#### Scenario: MyWhoosh cannot be opened
- **WHEN** the rider clicks "Open MyWhoosh" and Windows cannot start it
- **THEN** a message bar shows "Could not open MyWhoosh" and "Start it from the Start menu.", and the log file records the reason

### Requirement: Buttons page
The Buttons page SHALL show a drawing of the right-hand Zwift Click V2 with a label at each of its buttons Y, Z, A, B and +. Each label SHALL name the action the app performs for that button, following the app's button assignment, and give a detail line with the button and how it acts. The page SHALL say that the assignment is fixed and that the press that wakes a sleeping controller does not shift or steer. Nothing on the page can be changed.

#### Scenario: Buttons page opened
- **WHEN** the user opens the Buttons page
- **THEN** it shows the controller drawing with a label pointing at each button: Y "Shift up" with "Y · one gear per press", B "Shift down" with "B · one gear per press", Z "Steer left" with "Z · while held", A "Steer right" with "A · while held", and + "No action" with "+ · not used"; and the line "The assignment is fixed. When the controller is asleep, the press that wakes it does not shift or steer."

#### Scenario: Labels follow the assignment
- **WHEN** the app's assignment gives a button another action
- **THEN** the Buttons page shows that action's label for the button, without a change to the page itself

#### Scenario: Page in a narrow window
- **WHEN** the user makes the window 640 pixels wide and opens the Buttons page
- **THEN** the whole drawing with all five labels is visible, smaller, without scrolling sideways

#### Scenario: Page read by a screen reader
- **WHEN** a screen reader reads the Buttons page
- **THEN** it reads the drawing as one image named "Right-hand Zwift Click V2 with the buttons Y, Z, A, B and +", then each label with its detail line, in the order Y, Z, A, B, +

### Requirement: General section on the Settings page
The Settings page SHALL start with a General section with the switches "Keep running when the window is closed" and "Start with Windows", in this order. Both SHALL have accessible names. The section SHALL say that the app keeps running in the notification area, and that it starts when the user signs in.

#### Scenario: General section shown
- **WHEN** the user opens the Settings page
- **THEN** the General section is the first one and shows "Keep running when the window is closed" in its saved state and "Start with Windows" as Windows has it

### Requirement: State dots follow the theme
The dots that show the state on the Controller and MyWhoosh cards SHALL use the colours of the app's current theme, light or dark, and SHALL change with the theme while the app is open, also when the state stays the same.

#### Scenario: Mode switched while connected
- **WHEN** the controller and MyWhoosh are connected and the user switches Windows from light to dark mode, or back
- **THEN** both dots take the new theme's green without a new connection or a restart

#### Scenario: State changes after the switch
- **WHEN** the state on a card changes after the user has switched the mode
- **THEN** its dot has the new state's colour in the current theme
