## ADDED Requirements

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
