# UI design

## Current design

Since 12 December 2026 the design is kept on a new design canvas, drawn from the app as it was then: the Status, Devices and Settings pages, each in the light and the dark theme. Later UI changes update this canvas first, and the developer approves the new version with the change.

- **Canvas:** [OpenBikeClick UI](https://claude.ai/artifact/MhLZWnygS3jHU4gG5vV36f). The link opens only for the developer.
- **Approved version:** `1797678649-0633`, on 2026-12-19, by the developer, with the change `start-with-windows` (the switch "Start with Windows" below "Keep running when the window is closed" in the General section of Settings, off by default; shorter captions on the Settings page).
- **Earlier versions:** `1797675374-b9a0`, on 2026-12-19, with the change `tray-icon` (the General section at the top of Settings with "Keep running when the window is closed", off by default; the icon in the notification area and its menu with Open and Quit; light and dark); `1797636731-79be`, on 2026-12-19, with the change `manual-connect` (the check box "Connect when the app starts" under the saved controller's address on Devices, laid out like a Wi-Fi network in Windows; that card's Connect button disabled while connected and enabled while the app waits for a manual connect; the Status page's controller card "Not connected" with a Connect button); `1797624805-76d7`, on 2026-12-18, with the change `buttons-page` (the Buttons page with our own drawing of the right-hand Click V2, traced from photos, and a label for each button; the Buttons item below Devices in every page's navigation pane); `1797610978-a7eb`, on 2026-12-18, with the change `obc-steering` (steering rows in the log; the steering warning as a message bar and on the MyWhoosh card, alone and together with the shifting warning); `1797458211-474e`, on 2026-12-16, with the change `open-mywhoosh` (the "Open MyWhoosh" button on the MyWhoosh card, always visible; disabled with the reason next to it while MyWhoosh runs or is not installed); `1797112651-f7c3`, on 2026-12-13, with the change `update-notice` (the update notice at the bottom of the window, the Updates section on Settings, and "Off" to the right of the switches); `1797111597-3db9`, on 2026-12-12, with the change `about-link` (the repository link in About).
- **Why a new canvas:** the milestone 3 artifact below could not be opened from the development tools any more. It stays the record of the first approval.

## Approved UI design (milestone 3)

This is the design of the OpenBikeClick window approved in milestone 3. The WinUI app in milestone 4 follows it (FR-22).

- **Artifact:** [OpenBikeClick UI](https://claude.ai/artifact/4GjNqZsXBpPrqmzkTcmiYK). The link opens only for the developer. No PNG exports were made; this README and the artifact are the record.
- **Approved version:** `1796980859-1ca9`
- **Approved on:** 2026-12-11, by the developer
- **Change:** `openspec/changes/ui-design` (archived under `openspec/changes/archive/`)

The approval covers the layout, content, states, wording and theme. It does not ask for pixel parity: the app uses the stock WinUI 3 controls named below, at their own sizes and spacing.

### Layout

Layout A: one window with a navigation pane on the left, holding Status, Devices and Settings. The window opens at 960 × 640. At the minimum width of 640 the pane shows icons only and the status cards stack.

App icon: concept C, "Click and signal" (a button sending a wireless press), on the canvas's App icon page. Concepts A and B were not chosen.

WinUI controls: Mica backdrop, NavigationView, cards as Borders, InfoBar for every error and warning, ListView, Button, ToggleSwitch, ProgressRing, HyperlinkButton. Segoe UI Variable, Windows accent colour. The theme follows Windows.

The status page shows:

- a Controller card: state, unit, battery, address;
- a MyWhoosh card: state, app ID and version, the advertised name and port;
- a log: time, event, details and latency, newest first. Shifts and connection events both appear in it.

Several messages at once stack as InfoBars, errors first.

### Frames

Every frame is drawn in the light theme and the dark theme, side by side. The artboard names are the canvas names.

| Id | State | Artboard |
|---|---|---|
| S1 | Riding | `S01-riding` |
| S1 | Riding, at the minimum width (640) | `S01n-riding-narrow` |
| S2 | Startup | `S02-startup` |
| S3 | Controller asleep | `S03-asleep` |
| S4 | Controller connecting | `S04-connecting` |
| S5 | Handshake failed | `S05-handshake-failed` |
| S6 | Connect failed | `S06-connect-failed` |
| S7 | No saved device | `S07-no-saved-device` |
| S8 | Press without MyWhoosh | `S08-press-without-mywhoosh` |
| S9 | MyWhoosh did not report shift support | `S09-no-shift-support` |
| S10 | Port in use | `S10-port-in-use` |
| S11 | Firewall hint | `S11-firewall-hint` |
| S12 | No Bluetooth adapter | `S12-no-adapter` |
| S13 | Bluetooth off | `S13-bluetooth-off` |
| S14 | Two messages at once | `S14-two-messages` |
| L1 | Device list, scanning | `L1-scanning` |
| L2 | Device list, connected | `L2-connected` |
| L3 | Device list, empty | `L3-empty` |
| T1 | Settings | `T1-settings` |

### Wording

Error and warning texts are the spec's error table word for word. These texts were proposed in the design and approved with it:

- **S3 Controller asleep:** "Asleep", "Press any button on it to wake it."
- **S7 No saved device:** "Choose your Zwift Click V2 (right unit) to start." with a "Choose controller" button.
- **S8 Press without MyWhoosh:** log rows read "Dropped: MyWhoosh not connected".
- **S11 Firewall hint:** "MyWhoosh has not connected yet. If MyWhoosh's search for OpenBikeControl devices doesn't find OpenBikeClick, check that Windows Firewall allows OpenBikeClick on private networks." When the hint appears is decided in milestone 4.
- **L3 Device list, empty:** "No controllers found yet", "Press any button on your Zwift Click V2 to wake it. It shows up here within a few seconds."
- **Device list:** "Only the right-hand Zwift Click V2 is listed. Connect it here only: do not pair it in Windows, MyWhoosh, Zwift or Zwift Companion."

Changed after approval, with the developer's approval on 11 December 2026, once the MyWhoosh check (winui-app task 9.5) showed that MyWhoosh does not connect by itself: the user has to search for OpenBikeControl devices on its pairing screen and accept OpenBikeClick.

- **MyWhoosh card, waiting:** "On MyWhoosh's pairing screen, search for OpenBikeControl devices and accept OpenBikeClick." It said "Open MyWhoosh on this PC. It finds OpenBikeClick by itself."
- **S11 Firewall hint:** the second sentence began "If MyWhoosh is open, check…".

The following are placeholders, filled in by the app:

- `[App ID]` and `[x.y.z]` on the MyWhoosh card;
- the button IDs in S9;
- the version on the Settings page.

The controller addresses and times in the frames are made up.
