## ADDED Requirements

### Requirement: State dots follow the theme
The dots that show the state on the Controller and MyWhoosh cards SHALL use the colours of the app's current theme, light or dark, and SHALL change with the theme while the app is open, also when the state stays the same.

#### Scenario: Mode switched while connected
- **WHEN** the controller and MyWhoosh are connected and the user switches Windows from light to dark mode, or back
- **THEN** both dots take the new theme's green without a new connection or a restart

#### Scenario: State changes after the switch
- **WHEN** the state on a card changes after the user has switched the mode
- **THEN** its dot has the new state's colour in the current theme
