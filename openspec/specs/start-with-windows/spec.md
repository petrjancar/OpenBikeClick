# start-with-windows Specification

## Purpose
Starts OpenBikeClick when the user signs in to Windows, if the user asked for it, so that the controller works without starting the app by hand.

## Requirements

### Requirement: Start with Windows on request
The app SHALL start when the user signs in to Windows only after the user turned on "Start with Windows". It SHALL be off after the first install. A change SHALL take effect at the next sign-in, without admin rights, and only for the current Windows user.

#### Scenario: First install
- **WHEN** the user installs and starts the app for the first time
- **THEN** "Start with Windows" is off, and the app does not start at the next sign-in

#### Scenario: Switched on
- **WHEN** the user turns the switch on and signs in to Windows again
- **THEN** OpenBikeClick starts by itself

#### Scenario: Switched off
- **WHEN** the user turns the switch off and signs in to Windows again
- **THEN** OpenBikeClick does not start, and Windows no longer lists it among the startup apps

### Requirement: Appearance when Windows starts the app
When Windows starts the app and "Keep running when the window is closed" is on, the app SHALL show only its icon in the notification area and SHALL NOT open its window. When that switch is off, or Windows does not show the icon, the app SHALL open its window. In both cases it SHALL otherwise behave as after a start by hand, including "Connect when the app starts".

#### Scenario: Starting as an icon
- **WHEN** both switches are on and the user signs in to Windows
- **THEN** the icon appears next to the clock, no window opens, and MyWhoosh can find the app

#### Scenario: Starting with the window
- **WHEN** "Start with Windows" is on, "Keep running when the window is closed" is off, and the user signs in to Windows
- **THEN** the window opens

#### Scenario: Icon not available
- **WHEN** both switches are on and Windows does not show the icon
- **THEN** the window opens

#### Scenario: Started by hand
- **WHEN** both switches are on and the user starts the app from the Start menu
- **THEN** the window opens

#### Scenario: Already running
- **WHEN** Windows starts the app while the user already runs it
- **THEN** the second process exits, and the running app stays as it is

### Requirement: Switch follows Windows
The switch SHALL show whether Windows will start this app at the next sign-in. It SHALL show off when the user turned the app off among the startup apps in Windows Settings or Task Manager. Turning the switch on SHALL allow the start again. When Windows refuses a change, the switch SHALL go back and the log SHALL say why.

#### Scenario: Turned off in Windows Settings
- **WHEN** the switch is on, the user turns OpenBikeClick off under Startup apps in Windows Settings, and returns to the Settings page
- **THEN** the switch shows off

#### Scenario: Turned on again in the app
- **WHEN** OpenBikeClick is turned off in Windows Settings and the user turns the switch on
- **THEN** the app starts at the next sign-in, and Windows Settings shows it as on

#### Scenario: Change refused
- **WHEN** Windows does not let the app change its startup entry
- **THEN** the switch shows the state that still applies, and the log has a warning with the reason
