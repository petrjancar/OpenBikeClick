## MODIFIED Requirements

### Requirement: One window following the approved design
The app SHALL show one WinUI 3 window in native Fluent design with a Mica backdrop and English text, laid out as the design approved in milestone 3 and its later approved versions (`docs/ui-design/README.md`): a navigation pane with Status, Devices and Buttons, and Settings at the bottom (FR-22). Any deviation from that design SHALL need the developer's approval.

#### Scenario: App starts
- **WHEN** the app starts
- **THEN** one window opens on the Status page, with Status, Devices and Buttons in the navigation pane and Settings at its bottom

#### Scenario: Narrow window
- **WHEN** the user makes the window 640 pixels wide
- **THEN** the navigation pane shows icons only and the Controller and MyWhoosh cards stack

## ADDED Requirements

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
