## Why

The app connects to the remembered controller as soon as it starts. A rider who starts the app long before a ride, or has it start with Windows later on, may not want it to take the controller yet: the Click V2 accepts only one central connection, so while the app holds it, another app on the PC or phone cannot use it. The developer asked on 16 December 2026 for a choice, made on the controller, between today's automatic connect and connecting by hand.

The same branch fixes a small flaw the developer found on the Buttons page: the controller drawing shows a step in its outline where the body meets the tab of the + button.

## What Changes

- The remembered controller gets a check box, "Connect when the app starts", on its card on the Devices page, laid out like a Wi-Fi network in Windows. It is ticked by default, so nothing changes for a rider who does not touch it.
- With the box cleared, the app starts without connecting. The Status page shows the controller as "Not connected" with a **Connect** button, and the Devices page offers Connect on the saved controller.
- Manual applies only to the first connect after the app starts. Once the rider has connected, the app reconnects by itself as today: after the controller sleeps or drops, after Windows resumes and after Bluetooth comes back.
- Before that first connect, Windows resuming or Bluetooth turning off and on does not connect the controller either.
- The choice is saved with the remembered controller. Forgetting the controller removes it; a newly chosen controller starts with the box ticked. A settings file from an older version means it is ticked.
- The app still remembers exactly one controller.
- The saved controller's Connect button stays visible on the Devices page. It is disabled while the app is connecting or connected to it, instead of being hidden.
- Buttons page: the outline of the controller drawing runs smoothly into the + tab, in both themes. The flaw is only in the app; the design canvas draws it correctly.
- The design canvas shows the Devices page with the check box, and the Status page waiting for a manual connect, in both themes. `docs/ui-design/README.md` records the approved version.
- The version of the next release becomes 0.6.1, as v0.6.0 is released.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `connection-recovery`: connecting to the remembered controller on startup depends on the new check box, and before the first manual connect neither resume nor Bluetooth coming back connects it.
- `settings`: the remembered controller also holds whether to connect to it when the app starts.
- `status-ui`: the controller card shows the state waiting for a manual connect with a Connect button; the device list shows the check box and keeps the saved controller's Connect button visible.

## Impact

- `src/OpenBikeClick.Core`: `RememberedController` and `JsonSettingsStore` gain the choice; `ControllerSupervisor` and `BridgeRuntime` gain a start that waits for the user, with a new link state.
- `src/OpenBikeClick.Presentation`: `StatusViewModel` and `DevicesViewModel` show the new state, the check box and Connect.
- `src/OpenBikeClick.App`: `DevicesPage.xaml`, `StatusPage.xaml` wiring, `AppServices.StartAsync`, and the outline path in `ButtonsPage.xaml`.
- `src/OpenBikeClick.App/OpenBikeClick.App.csproj` and `CONTRIBUTING.md`: version 0.6.1.
- Tests in `OpenBikeClick.Core.Tests` and `OpenBikeClick.Presentation.Tests`.
- No change to the OpenBikeControl server. No new dependency.
