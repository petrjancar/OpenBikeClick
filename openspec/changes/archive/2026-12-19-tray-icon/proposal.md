## Why

Closing the window quits the app, so a rider has to keep the window open, or minimized on the taskbar, for the whole ride. The developer asked on 16 December 2026 for an option that sends the app to the notification area instead, and on 19 December for a simple first version: a left click on the icon opens the window, a right click shows a small menu with Open and Quit.

## What Changes

- Settings gets a **General** section at the top with the switch "Keep running when the window is closed". It is off by default, so closing the window quits the app as today.
- With the switch on, OpenBikeClick has an icon in the notification area, next to the clock, for as long as the app runs. The window's close button hides the window, and shifting and steering go on.
- A left click on the icon opens the window. A right click shows a Windows menu with **Open** and **Quit**. Quit does what closing the window does today.
- Switching it on or off takes effect at once, without a restart.
- Starting the app again while its window is hidden shows the window.
- When Windows cannot show the icon, closing the window quits the app, so the app never runs without a way to reach it.
- The installer's and the uninstaller's question to close the running app also says how to quit it from the icon.
- The design canvas shows the new section and the icon with its menu, in both themes. `docs/ui-design/README.md` records the approved version.
- The version of the next release becomes 0.7.1, as v0.7.0 is released.

Not in this version: states or battery in the icon or its menu, notifications, starting hidden, and starting with Windows.

## Capabilities

### New Capabilities

- `notification-area`: the icon next to the clock, when it is shown, what its clicks and its menu do, and how the app keeps running without its window.

### Modified Capabilities

- `status-ui`: closing the window quits the app only while the new switch is off; a second launch also shows a hidden window; the Settings page gets the General section.
- `settings`: the settings hold the new switch, off by default.
- `distribution`: the question to close the running app also covers an app that runs without its window.

## Impact

- `src/OpenBikeClick.Core`: `AppSettings` and `JsonSettingsStore` gain the switch.
- `src/OpenBikeClick.Presentation`: `SettingsViewModel` gains the switch; a new class decides between hiding and quitting and drives the icon through an interface.
- `src/OpenBikeClick.App`: a thin Windows adapter for the icon and its menu, `App.xaml.cs`, `MainWindow.xaml.cs`, `Program.cs`, `SettingsPage.xaml`, `NativeMethods.txt`.
- `installer/OpenBikeClick.iss`: the two messages.
- `src/OpenBikeClick.App/OpenBikeClick.App.csproj` and `CONTRIBUTING.md`: version 0.7.1. `README.md`: the switch, and how to quit before an update.
- Tests in `OpenBikeClick.Core.Tests` and `OpenBikeClick.Presentation.Tests`.
- No change to the controller link or the OpenBikeControl server. No new dependency.
