## Context

See proposal.md - Why. Today `App.OnLaunched` creates `MainWindow` and `AppServices`; `MainWindow.Closed` disposes the services and calls `Exit()`. `Program.Main` lets one instance run: a second launch redirects its activation, the first instance runs `MainWindow.BringToFront`, and the second process gives its right to the foreground away with `SetForegroundWindow(process.MainWindowHandle)`. That handle is 0 for a process whose window is hidden.

The installer never closes the app. It waits for the mutex `OpenBikeClick.Running` to disappear and shows Inno Setup's own text: close all instances, then OK. A rider whose window is hidden sees no instance to close.

The Windows App SDK has no API for the notification area. Windows offers `Shell_NotifyIcon`. The project already generates its Win32 calls with CsWin32.

## Goals / Non-Goals

**Goals:**

- The app never runs without a window and without an icon.
- The decisions (show the icon or not, hide or quit) are tested without Windows; the adapter only passes calls on.

**Non-Goals:**

- Telling a rider whose window is hidden about errors. The window shows them when it is opened, as it does today after being minimized.
- Starting hidden. That belongs to the later change for starting with Windows.

## Decisions

### D1. One setting, off by default

`AppSettings` gains `bool KeepRunningWhenClosed = false`, saved as `keepRunningWhenClosed`. A file without it reads as off, so nobody's close button changes its meaning with an update. `SettingsViewModel` gets a property like the other switches.

The icon is there only while the switch is on. *Alternative:* an icon for every rider, always. Rejected: riders who close the app with its window would get an icon with no use.

### D2. `NotificationAreaController` in Presentation decides

A new interface `INotificationAreaIcon` has `bool Show()`, which also checks that an icon shown earlier is still there, `void Hide()` and the events `OpenRequested` and `QuitRequested`. `NotificationAreaController` takes it, `SettingsService`, `IUiDispatcher` and `IAppActions`, which gains `ShowWindow()` and `Quit()`:

| Event | Result |
|---|---|
| App starts, or the setting changes | on → `Show()`, off → `Hide()` |
| `OpenRequested` | `IAppActions.ShowWindow()` |
| `QuitRequested` | `IAppActions.Quit()` |
| The window is being closed: `bool ShouldHideOnClose()` | true only when the setting is on and `Show()`, called once more, says that the icon is there |

`SettingsService` gets a `Changed` event, raised after `Update`, so the controller does not depend on the Settings page.

`MainWindow` handles `AppWindow.Closing`: when `ShouldHideOnClose()` is true and the app is not quitting, it cancels the close and calls `AppWindow.Hide()`. `Quit()` sets a flag and closes the window, so quitting runs through the same `OnClosed` as today, which also removes the icon. `BringToFront` calls `AppWindow.Show()` first.

### D3. The icon: `Shell_NotifyIcon` through CsWin32

`NotificationAreaIcon` in the App project owns a hidden top-level Win32 window on the UI thread that receives the icon's messages. It is not a message-only window, because those do not get the `TaskbarCreated` broadcast, after which the icon has to be added again when Explorer restarts. `NOTIFYICON_VERSION_4` gives one message for a click and for Enter, and one for a right click and the context menu key. The picture is the small size of `Assets/AppIcon.ico` for the taskbar's DPI.

The icon is identified by its window and a number, not by a GUID: Windows ties a GUID to the path of an unsigned program, so a development build and the installed app would block each other.

*Alternative:* the H.NotifyIcon library (MIT). Rejected: one more dependency for one icon and two menu items.

### D4. The menu: a Windows popup menu that follows the theme

`TrackPopupMenuEx` shows the standard Windows menu, which brings the keyboard, screen readers, the right place above the taskbar and closing on a click elsewhere. The menu's window is brought to the foreground before, and a `WM_NULL` is posted after, as Windows documents for menus of notification icons.

Windows draws such a menu light even in dark mode unless the app asks for dark menus. The only way to ask is `SetPreferredAppMode` in `uxtheme.dll`, which many desktop apps use but Microsoft does not document. The adapter calls it once at startup with "allow dark". If a later Windows drops it, the call fails quietly and the menu is light; nothing else depends on it.

*Alternative:* a WinUI `MenuFlyout`. Rejected for this version: it needs a window of its own to open from, and its own handling of focus and of closing.

### D5. Second launch

Before redirecting, the second process calls `AllowSetForegroundWindow` with the first instance's process id. That works also when the first has no visible window, so it replaces the call that uses `MainWindowHandle`.

### D6. The installer's words

`OpenBikeClick.iss` overrides `SetupAppRunningError` and `UninstallAppRunningError`:

> OpenBikeClick is running. Close its window. If only its icon is left next to the clock, right-click the icon and choose Quit.
>
> Then click OK to continue, or Cancel to exit.

### D7. Version 0.7.1

The patch bump after the 0.7.0 release is a commit of this branch. The release pull request chooses the final number.

## Risks / Trade-offs

- [Windows 11 puts a new icon behind the arrow for hidden icons] → An app cannot change that. The Settings text says "next to the clock", and the README tells how to drag the icon out.
- [A rider forgets the app runs, and it keeps the controller] → The switch is off by default and its text says how to quit.
- [Windows signs out or shuts down while the window is hidden] → Hiding applies only to closing the window, not to the end of the session, which the adapter must not block. The developer checks it.
- [The dark menu relies on an undocumented call] → See D4: without it the menu is light and works.
