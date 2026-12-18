## Context

See proposal.md - Why. MyWhoosh for Windows is a Microsoft Store package. On the developer's PC (version 6.4.1.0) the package family is `MyWhooshTechnologyService.644173E064ED2_eps1123pz0kt0`. Windows lists two entries for it: `…!MYWHOOSH`, the game, and `…!UEPREREQSETUP`, a setup program for prerequisites. The package holds two programs named `MyWhoosh.exe`: a small launcher and the game.

## Goals / Non-Goals

**Goals:**

- One click in OpenBikeClick starts MyWhoosh, always from the same place.

**Non-Goals:**

- Starting MyWhoosh by itself when OpenBikeClick starts.
- Switching to the window of a running MyWhoosh.
- Driving MyWhoosh in any other way: actions go only through OpenBikeControl.
- Finding a MyWhoosh that was not installed from the Microsoft Store.
- A link to the Microsoft Store when MyWhoosh is missing.

## Decisions

### D1. Always visible, at the bottom of the MyWhoosh card

The first proposal hid the button once MyWhoosh was connected and when it was not installed. The developer rejected that on 16 December 2026: controls that come and go are a poor pattern, because the rider cannot learn where they are or why they are missing. The button is therefore always on the card. It is a standard button, not an accent one, so it does not compete with "Choose controller" on the first run.

### D2. Enabled only when a click would start MyWhoosh

The button is enabled when MyWhoosh is installed and not running. While MyWhoosh runs, the button is disabled with "MyWhoosh is running.", whether MyWhoosh is connected or not. If both reasons apply, for example with a MyWhoosh from another source, "MyWhoosh is running." wins.

Alternative: keep the button enabled while MyWhoosh runs and bring its window to the front. Rejected by the developer on 16 December 2026: the button then does what its label says, and nothing else. The taskbar already switches to a running MyWhoosh.

### D3. The reason is text next to the button, not a tooltip

WinUI shows no tooltip on a disabled button, and the keyboard cannot reach one. The reason therefore stands next to the button in the secondary text colour. It is also set as the button's help text for screen readers.

### D4. Find and start the Store app through its package

The adapter asks `PackageManager.FindPackagesForUser("", family)` for the package, takes the app list entry whose ID ends in `!MYWHOOSH`, and calls `LaunchAsync` on it. The ID must be matched, because the package has a second entry. The lookup needs no administrator rights: it was tried on the developer's PC, and an unknown family returns an empty list.

The lookup runs when the app starts and each time its window is activated. A rider who installs MyWhoosh and comes back sees the button enabled, and nothing has to poll. The return is one of the foreground events of D5, so it needs no code of its own.

Alternative: start `explorer.exe shell:AppsFolder\<app ID>`. Rejected because it reports no failure.

### D5. Windows events tell when MyWhoosh starts and ends, no polling

MyWhoosh runs when there is a process named `MyWhoosh`. Both the launcher and the game have that name. The app looks for it when it starts, right after a click, and when Windows reports one of two events:

- **Start:** `SetWinEventHook` with `EVENT_SYSTEM_FOREGROUND` reports that another window came to the front, which a starting MyWhoosh does, and so does the rider's return to OpenBikeClick. The hook is out of context: nothing is loaded into other programs, and it needs no administrator rights. The app uses the event only as a signal to look for the process, and reads nothing from the other window.
- **End:** `Process.Exited` of the MyWhoosh processes found. The app then looks again, because the launcher may end while the game runs on.

While MyWhoosh runs, the app only waits for its end and ignores the foreground events, so it does no work for this during a ride. The lookup runs off the UI thread.

To keep a double click from starting MyWhoosh twice, the command is disabled while a start is in progress, and the adapter looks for the process once more before it starts anything. After the start it waits up to 5 seconds for the process to appear, so that the button does not become enabled in between.

Alternatives:

- Look every 2 seconds. Measured on the developer's PC with 331 processes: about 6 ms of processor time per look, 0.3 % of one core. That is cheap, but it runs during the whole ride and the button can be 2 seconds behind. It is the fallback if the events prove unreliable with MyWhoosh.
- Process start events from WMI. They need administrator rights.
- The OpenBikeControl connection alone. It is not enough, because MyWhoosh runs for a while before it connects.

### D6. The operating system stays behind an interface

`IMyWhooshApp` in the Presentation project has the installed and the running state, an event for their change, and `OpenAsync()`, which returns whether MyWhoosh was opened. `StatusViewModel` decides the button's state, the text and the message, and is unit-tested with a fake. The adapter in the App project is thin, logs the reason of a failure to the log file, and is checked by the developer.

### D7. A failure is a message bar

"Could not open MyWhoosh" with "Start it from the Start menu." is an error bar like the others on the page. It goes away on the next click, or when MyWhoosh runs or connects, because its cause is then gone.

## Risks / Trade-offs

- [MyWhoosh changes its package family or app ID] -> The card would say "MyWhoosh is not installed." although it is. Shifting keeps working. The ID is kept in one place, so the fix is one line.
- [MyWhoosh starts without its window coming to the front] -> The button stays enabled until the next window switch, at the latest when the rider returns to OpenBikeClick. A click in between starts nothing, because the adapter looks first.
- [MyWhoosh leaves a process behind after it is closed] -> The button would stay disabled although no window is open. The developer checks it by closing MyWhoosh.
- [The connected card is one button taller, so the log is a little shorter] -> Accepted.
