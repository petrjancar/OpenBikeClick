## MODIFIED Requirements

### Requirement: Remembered controller
The settings SHALL hold the chosen controller's Bluetooth address, model and display name (FR-9), and whether to connect to it when the app starts, on by default. Choosing a controller SHALL save it with that choice on; forgetting it SHALL remove it with its choice. A change of the choice SHALL be saved at once.

#### Scenario: Controller chosen
- **WHEN** the user connects to a right-hand Click V2 from the device list
- **THEN** its address, model and name are saved with "Connect when the app starts" ticked, and the next start reconnects to it

#### Scenario: Controller forgotten
- **WHEN** the user forgets the remembered controller
- **THEN** no controller is saved, and the next start connects to none

#### Scenario: Box cleared
- **WHEN** the user clears "Connect when the app starts" for the remembered controller
- **THEN** the setting is saved at once, and the next start does not connect until the user asks

#### Scenario: Settings file without the choice
- **WHEN** the app starts with a `settings.json` that remembers a controller but was written by a version without the choice
- **THEN** the controller is remembered with "Connect when the app starts" ticked
