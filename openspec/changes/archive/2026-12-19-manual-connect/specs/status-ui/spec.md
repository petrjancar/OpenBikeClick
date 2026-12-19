## MODIFIED Requirements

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
