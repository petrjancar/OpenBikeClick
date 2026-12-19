## Context

See proposal.md - Why. The app is unpackaged, so the `StartupTask` API of packaged apps is not available to it. Windows starts the programs named in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` when the user signs in, and lists them under Startup apps in Windows Settings and Task Manager. When the user turns one off there, Windows keeps the `Run` value and notes the choice under `...\Explorer\StartupApproved\Run`, in a binary value of the same name.

Since `tray-icon`, `NotificationAreaController` decides whether closing the window hides it, and `ShouldHideOnClose()` makes sure that the icon is there. `App.OnLaunched` always activates the window. A second launch is redirected to the first instance, which brings its window to the front.

## Goals / Non-Goals

**Goals:**

- One source of truth: the switch and Windows never disagree.
- The logic (the command, what counts as on, starting hidden) is tested without the registry.

**Non-Goals:**

- Starting before sign-in, or for other Windows users.
- A third switch for "start hidden". "Keep running when the window is closed" already says that the rider wants the app as an icon.

## Decisions

### D1. The `Run` value is the setting

The state lives only in Windows, not in `settings.json`. A copy there would be wrong as soon as the rider uses Windows Settings, or uninstalls and installs again.

The value is named `OpenBikeClick` and holds `"<path of this exe>" --startup`. *Alternatives:* a shortcut in the Startup folder, which needs COM to write and is easier to break; a scheduled task, which is hidden from Startup apps. Both rejected.

### D2. `IStartupEntry` and `StartupSwitch`

A thin adapter in the App project, `RegistryStartupEntry : IStartupEntry`, reads and writes the two registry values. `StartupSwitch` in Presentation holds the logic:

| Registry | Switch |
|---|---|
| no `Run` value | off |
| `Run` starts another program file, such as a development build | off; turning on replaces it |
| `Run` starts this exe, no `StartupApproved` value or its first byte is even | on |
| `Run` starts this exe, the first byte of `StartupApproved` is odd | off (turned off in Windows) |

Turning on writes `Run` and deletes the `StartupApproved` value, which Windows reads as allowed. Turning off deletes both. An `IOException`, `UnauthorizedAccessException` or `SecurityException` becomes a warning in the log, and the switch shows the state read back.

Microsoft does not document `StartupApproved`. The app only reads its first byte and deletes the app's own value, and only when the rider turns the switch. If a later Windows changes the format, the switch may show on although Windows has the app turned off; nothing else depends on it.

`SettingsViewModel.StartWithWindows` uses `StartupSwitch`. The state is read again whenever the Settings page is shown or the window is activated, so a change in Windows Settings appears when the rider comes back.

### D3. Starting as an icon

`--startup` tells the app that Windows started it. `NotificationAreaController.ShouldStartHidden(bool startedByWindows)` is true only for such a start, with "Keep running when the window is closed" on and the icon shown. Then `App.OnLaunched` does not activate the window; a click on the icon shows it as after closing. The runtime starts in both cases.

At sign-in the taskbar may not be ready. If Windows refuses the icon then, the window opens, and the icon is added when the taskbar announces itself (`TaskbarCreated`). For this `NotificationAreaIcon` remembers that the icon is wanted, not only that it is shown.

### D4. Second launch by Windows

When `--startup` finds the app already running, the process ends without redirecting, so it does not open a window the rider did not ask for.

### D5. Installer

`OpenBikeClick.iss` gets two `[Registry]` entries with `ValueType: none` and `uninsdeletevalue dontcreatekey`: installing writes nothing, uninstalling deletes both values. The installed path stays the same over upgrades, so the `Run` value stays valid.

## Risks / Trade-offs

- [The controller accepts one connection, and the app now takes it at every sign-in] → The rider can clear "Connect when the app starts"; the README says so next to the switch.
- [With the app started as an icon, the rider does not see the update notice or a warning until the window is opened] → Same as with a hidden window today.
- [A registry cleaner or security program removes the `Run` value] → The switch shows off, as Windows will do.
