## Context

See proposal.md - Why. Today `AppServices.StartAsync` passes the remembered address to `BridgeRuntime.StartAsync(target, …)`, which starts the OBC server and `ControllerSupervisor.StartAsync(target, …)`. The supervisor's `RestartAsync` reports `NoController` without a target, `Unavailable` while Bluetooth is missing or off, and otherwise starts its reconnect loop, which never gives up. It runs `RestartAsync` again on every target change, on a Bluetooth change, and through `BridgeRuntime.ResumeAsync` after Windows resumes, which passes `_supervisor.Target` back in.

`AppSettings.Controller` is a `RememberedController(Address, Model, Side, Name)`, written by `JsonSettingsStore` as a nested JSON object. The Devices page (`DevicesViewModel`, `DevicesPage.xaml`) hides Connect on the saved controller (`CanConnect => !IsSaved`), because the app connects it by itself. The Status page's controller card is a `StatusCard` with an optional action button; today the only action is "Choose controller".

The developer decided on 16 December 2026: manual applies only to the first connect after the app starts; after a drop or sleep the app reconnects by itself; the app keeps remembering exactly one controller. The developer also does not want buttons to disappear: a button that cannot be used now is disabled.

## Goals / Non-Goals

**Goals:**

- A rider can keep the app from taking the controller until they ask, without losing the automatic reconnects once riding.
- Nothing changes for a rider who leaves the box ticked, including one upgrading from 0.6.0.

**Non-Goals:**

- A Disconnect button, or stopping the reconnects after the first connect. Not asked for; Forget remains the way to let the controller go.
- Remembering more than one controller.
- Starting with Windows and the notification area icon. They are separate backlog items.

## Decisions

### D1. The choice belongs to the remembered controller

`RememberedController` gains `bool ConnectOnStartup = true`, saved as `connectOnStartup` inside the controller object of `settings.json`. A missing field reads as `true`, so an older file keeps today's behaviour. Forgetting the controller removes the choice with it, and choosing a controller from the list saves it ticked.

Connecting the saved controller again from the list keeps its choice: `DevicesViewModel.ConnectAsync` writes a new `RememberedController` only when the address differs from the saved one.

Alternative: an app-wide setting on the Settings page. Not chosen: the developer asked for the choice "at the controller", and with one remembered controller the two are the same to the rider, while the Devices card is where the rider looks at that controller.

### D2. A new link state, "waiting for you"

`ControllerLinkState` gains `WaitingForConnect`: a controller is chosen, and the app waits for the user before it looks for it. The supervisor keeps a flag next to its target:

- `StartAsync(target, waitForUser, …)` sets it. `AppServices` passes `waitForUser: !controller.ConnectOnStartup`.
- `SetTargetAsync(address)` clears it, so Connect from the list and Forget behave as today.
- `RestartAsync` checks it after the target and the Bluetooth adapter: no target still reads `NoController`, Bluetooth missing or off still reads `Unavailable`, and only then a set flag reads `WaitingForConnect` without starting the loop.
- `BridgeRuntime.ResumeAsync` passes the flag back in with the target, so a resume before the first connect keeps waiting, and a resume after it reconnects as today. A Bluetooth change runs `RestartAsync`, which keeps the flag in the same way.

`IBridgeRuntime` gains `Task ConnectAsync()`, which is `SetTargetAsync(Target)`: it clears the flag and starts the loop. The state machine stays explicit, and the tests drive it with the fake transport and adapter like the existing supervisor tests.

Alternative: start the runtime with no target and let the window remember the address. Not chosen: the runtime would report "No controller" while a controller is remembered, and resume and Bluetooth handling would need the window's help.

### D3. The Status page waits with a Connect button

For `WaitingForConnect` the controller card shows the tone `Idle`, the state "Not connected", the line "Zwift Click V2 · right unit", the second line "Press Connect when you are ready to ride." and the action "Connect". The action runs `IBridgeRuntime.ConnectAsync`; the card then shows "Connecting…" as today. `StatusCard` keeps one action text; the view model decides by state which command the button runs, as it does for message bar actions.

The tone and second line tell this state apart from a failed connect, which also reads "Not connected" but has the error tone and the "Try again" message.

### D4. The Devices card shows a check box and keeps Connect

The saved controller's card gets a `CheckBox` "Connect when the app starts" under its address, inside the same block, with no divider and no hint, laid out as Windows shows its check box "Connect automatically" under a Wi-Fi network. The developer chose this look on 19 December 2026 over a switch in a separate row, and kept the label "Connect when the app starts", which says when it applies. It is bound two-way to a `DeviceItem.ConnectOnStartup` property that `DevicesViewModel` saves through `SettingsService.Update` at once. Other cards do not show it.

Connect is visible on every card. On the saved card it is enabled only in `WaitingForConnect`. In every other state the app is already trying to connect it, is connected, or cannot use Bluetooth, so the button is disabled; the existing "Connecting…" and "Connected" marks, and the Status page's messages, give the reason. A failed connect keeps its "Try again" on the Status page. Connect on another card stays enabled and works as today.

A change of the box applies at the next start. Clearing it does not disconnect, and ticking it while waiting does not connect: the button next to it does that, and a check box that also acts at once would be harder to predict.

### D5. The body's outline is centred on its edge, like the tab's

In `ButtonsPage.xaml` the body and the + tab are each drawn twice: first with the 4 px outline, then filled over it, so that only the outer half of the outline shows. The tab is a `Path`, whose stroke is centred on its edge, so its outline adds 2 px outside the tab. The body is a rotated `Rectangle`, and XAML draws a `Rectangle`'s stroke inside its bounds, so the body gets no outline outside its edge. Where the tab meets the body, the tab is therefore 2 px wider on each side than the body: that is the step. The canvas draws both as SVG shapes, whose strokes are both centred, and has no step; a render of its geometry with and without the closing `Z` of the tab showed no difference, so the closed tab path is not the cause.

The outline rectangle grows by 2 px on each side, keeping its centre: `Canvas.Left` and `Canvas.Top` 177.15, `Width` and `Height` 205.7, radii 74, rotation centre 102.85. Its 4 px stroke then lies on the body's edge as on the canvas, and the filled body rectangle stays as it is. The canvas needs no change.

A unit test cannot see this, so the regression check is visual: screenshots of the Buttons page in both themes before and after, compared at the tab.

### D6. Version 0.6.1

The first commit after the proposal raises `VersionPrefix` to 0.6.1 and the example in `CONTRIBUTING.md`, as after 0.5.0, so `build-test` passes again on this branch.

## Risks / Trade-offs

- [A rider clears the box, forgets it, and wonders why shifting does not work] → the Status page says "Not connected" with a Connect button and the reason line, which is the first page the app opens.
- [MyWhoosh is waiting for the controller in manual mode] → the OBC server still starts at once, so MyWhoosh connects and the first shift works after Connect.
- [Changing `StartAsync`'s signature touches the runtime tests] → the new parameter is optional and defaults to today's behaviour.
