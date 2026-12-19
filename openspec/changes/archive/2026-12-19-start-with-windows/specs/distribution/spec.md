## ADDED Requirements

### Requirement: Start with Windows kept over an upgrade
The installer SHALL NOT turn "Start with Windows" on or off. An upgrade SHALL leave it as the user set it.

#### Scenario: Upgrade with the switch on
- **WHEN** "Start with Windows" is on and the user installs a newer version
- **THEN** the switch is still on, and the new version starts at the next sign-in

#### Scenario: Install with the switch off
- **WHEN** the user installs the app, for the first time or over an older version with the switch off
- **THEN** Windows does not start the app at the next sign-in

## MODIFIED Requirements

### Requirement: Uninstalling
The installer SHALL register an uninstaller in Windows (FR-27). Uninstalling SHALL remove the app's files, the Start menu shortcut, the Windows app entry and the entry that starts the app with Windows, and SHALL keep the settings and logs in `%LocalAppData%\OpenBikeClick`.

#### Scenario: Uninstall
- **WHEN** the user uninstalls OpenBikeClick in Windows Settings
- **THEN** the app's folder, the shortcut and the entry are gone, and `%LocalAppData%\OpenBikeClick` is unchanged

#### Scenario: Uninstall with Start with Windows on
- **WHEN** "Start with Windows" is on and the user uninstalls the app
- **THEN** Windows no longer lists OpenBikeClick among the startup apps and starts nothing at the next sign-in
