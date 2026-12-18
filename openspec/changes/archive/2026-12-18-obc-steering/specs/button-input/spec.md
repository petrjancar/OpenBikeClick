## MODIFIED Requirements

### Requirement: Fixed button assignment
For the right-hand Click V2, Y SHALL map to shift up, B to shift down, Z to steer left and A to steer right. + SHALL map to no action.

#### Scenario: Shift buttons
- **WHEN** Y is pressed, and later B is pressed
- **THEN** the first press maps to shift up and the second to shift down (test scenario 1)

#### Scenario: Steering buttons
- **WHEN** Z is pressed, and later A is pressed
- **THEN** the first press maps to steer left and the second to steer right

#### Scenario: Other buttons
- **WHEN** + is pressed on the right-hand Click V2
- **THEN** the press maps to no action and nothing is sent (test scenario 2)
