## Why

A rider has to start OpenBikeClick before every ride. The developer asked for an option to start it with Windows, off at first, as the last feature before release 1.0.0. The change `tray-icon` prepared the ground: the app can run as an icon next to the clock, so it can start without a window in the way.

## What Changes

- The **General** section of Settings gets a second switch, "Start with Windows", off by default. Nothing starts by itself until the rider turns it on.
- With it on, Windows starts OpenBikeClick when the rider signs in. When "Keep running when the window is closed" is on too, only the icon next to the clock appears; otherwise the window opens as after a start by hand.
- The switch shows what Windows will do. When the rider turns OpenBikeClick off under Startup apps in Windows Settings or Task Manager, the switch shows Off, and turning it on in the app allows the start again.
- The captions on the Settings page get shorter, as the developer asked after trying the switch. The line about what the update check sends goes; the README still says it.
- The uninstaller removes the entry. Installing a newer version keeps it.
- The design canvas shows the new switch in both themes. `docs/ui-design/README.md` records the approved version.

Not in this change: the version number. Release 1.0.0 follows in its own pull request.

## Capabilities

### New Capabilities

- `start-with-windows`: starting the app when the user signs in to Windows, how it appears then, and how the switch follows Windows' own startup settings.

### Modified Capabilities

- `notification-area`: the window opens at the start when the user starts the app; `start-with-windows` covers a start by Windows.
- `status-ui`: the General section of the Settings page gets the second switch; the Updates section no longer says what the check sends.
- `distribution`: uninstalling also removes the entry that starts the app with Windows, and an upgrade keeps it.

## Impact

- `src/OpenBikeClick.Presentation`: `SettingsViewModel` gains the switch; an interface for the startup entry with its testable logic; `NotificationAreaController` decides whether the app starts hidden.
- `src/OpenBikeClick.App`: a thin registry adapter, `Program.cs`, `App.xaml.cs`, `NotificationAreaIcon.cs`, `SettingsPage.xaml`.
- `installer/OpenBikeClick.iss` and `installer/test-installer.ps1`.
- `README.md`, `docs/ui-design/README.md`. Tests in `OpenBikeClick.Presentation.Tests`.
- `settings.json` does not change. No new dependency, no admin rights.
