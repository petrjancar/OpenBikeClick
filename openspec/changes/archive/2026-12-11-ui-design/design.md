# Design

## Context

The app's states already exist in `OpenBikeClick.Core`, so the design draws what milestone 4 will bind to, not guesses:

- **Controller:** `ControllerSessionState` is `Disconnected`, `WaitingForAdvertisement`, `Connecting`, `Handshaking`, `Ready` or `HandshakeFailed`. A failed connect ends with `ConnectOutcome.ConnectFailed` or `NotFound`. Battery comes from `BatteryChanged`.
- **Controller sleep is normal:** the right-hand Click V2 drops the link about 60 s after its last press and sleeps until a button is pressed (click-reader, Verified). Most of a ride's pauses therefore show the controller as "waiting", and the window must say this calmly, with how to wake it, not as an error.
- **MyWhoosh:** `ObcServer` listens and advertises, holds at most one client, reads its App Info (app id, version, buttons), warns "MyWhoosh did not report shift support", falls back to another port with "Port 47811 is in use", and reports every press as sent (with latency) or dropped (with a reason such as "no client connected").
- **Errors:** the spec's error table has eight rows; "Second instance" has no screen (the existing window is activated).
- **Tooling:** Claude Design here is the account's Design type for artifacts. An artifact starts private to the developer, is built as HTML, and keeps versions.

## Goals / Non-Goals

**Goals:**
- One design the developer can approve frame by frame, where every state and every error message in D3 has a frame.
- A design that WinUI 3 can build with stock controls, so milestone 4 implements it without custom drawing.
- A record in the repository that outlives the private artifact.

**Non-Goals:**
- Pixel parity between the HTML frames and WinUI. Approval covers layout, content, states, wording and theme, not exact spacing or font rendering.
- Animations, transitions, icons drawn from scratch, or an app logo beyond a placeholder.
- Any interaction not in the spec, such as a port setting, a theme picker or a log filter.

## Decisions

### D1. One Design artifact, one frame per screen and state

The design is one artifact made from the Design type, titled "OpenBikeClick UI". Each frame shows the whole window at its default size, has an id (for example `S3`) and a caption naming its state. Light and dark versions of a frame sit side by side. Using one artifact keeps every frame under one link and one version number, which is what the approval records.

Alternatives: one artifact per screen (several links and versions to approve, easy to approve out of step) or Figma (not the tool the spec names).

### D2. Two layout options first, then the full design

The first round shows only the main state (controller ready, MyWhoosh connected, a few log rows) in two layouts:

- **A. Navigation pane:** a WinUI `NavigationView` with Status, Devices and Settings pages.
- **B. Single page:** the status screen is the whole window; the device list opens as a pane or dialog from the controller card, and settings from a button in the title area.

The developer picks one (or a mix) before the remaining frames are drawn, so feedback on structure does not have to be redone across 20 frames.

### D3. Frames to draw (the coverage checklist)

The controller and MyWhoosh parts of the status screen change independently. Each state of one part is drawn with the other part in its normal state, and two frames show combinations that occur at startup and after an error.

| Id | Frame | What it shows |
|---|---|---|
| S1 | Riding | Controller ready (name "Zwift Click V2", right unit, battery), MyWhoosh connected (app id and version), live log with shift up and shift down rows, timestamps and latency in ms |
| S2 | Startup | Controller connecting to the saved device; MyWhoosh "waiting for MyWhoosh", listening port shown |
| S3 | Controller asleep | Controller waiting: "Controller is asleep. Press any button on it to wake it." MyWhoosh connected. The log shows when the link dropped |
| S4 | Controller connecting | "Connecting…", covering `Connecting` and `Handshaking` |
| S5 | Handshake failed | Warning "Controller handshake failed"; the log row carries the raw bytes |
| S6 | Connect failed | Error "Could not connect; make sure the controller is not paired in another app" (FR-13), with a retry action |
| S7 | No saved device | First start: the controller part invites the user to choose a controller, leading to the device list |
| S8 | Press without MyWhoosh | Controller ready, MyWhoosh waiting; log rows marked "dropped: MyWhoosh not connected" |
| S9 | No shift support | MyWhoosh connected with the warning "MyWhoosh did not report shift support" |
| S10 | Port in use | Warning "Port 47811 is in use", with the port actually used |
| S11 | Firewall hint | MyWhoosh waiting for some minutes; hint to allow the app in Windows Firewall for private networks |
| S12 | No Bluetooth adapter | Error "No Bluetooth adapter found" |
| S13 | Bluetooth off | Error "Bluetooth is off" with a link to Windows Bluetooth settings |
| S14 | Two messages at once | Bluetooth off and port in use together, to fix how messages stack |
| L1 | Device list, scanning | Scan running, two right-hand Click V2 units found (name and address), the saved one marked |
| L2 | Device list, connected | The connected unit with Forget; Connect on the other |
| L3 | Device list, empty | Scanning with nothing found; hint to press a button on the controller to wake it, and that only the right-hand Click V2 is supported |
| T1 | Settings | Raw BLE dump on/off; the log folder path as read-only text; app version |

Every frame exists in light and dark. Wording follows the spec's error table and Core's messages exactly; where the table gives no words (S3, S7, S8, S11, L3) the design proposes them and the developer approves them with the rest.

### D4. Stock WinUI 3 look

Frames use only what WinUI 3 provides out of the box: Mica window backdrop, `NavigationView` (layout A), cards built from `Border` with the theme's card brushes, `InfoBar` for every error and warning (severity Error, Warning or Informational), `ListView` for devices and the log, `Button`, `ToggleSwitch`, `ProgressRing`, `HyperlinkButton`. Text uses Segoe UI Variable and the Fluent type ramp; the accent is the Windows default blue. The default window size is 960 × 640, and one frame (S1) is also drawn at the minimum width of 640 to show how the layout narrows.

Alternative: a custom-styled dashboard. Rejected because the spec asks for native Fluent design (FR-22) and custom drawing would make milestone 4 larger.

### D5. What settings contain

Only what the spec names: the raw BLE dump switch (Logging section). The log folder is shown as text so the developer knows where to look; opening it, changing ports, themes or log levels are not added. Theme follows Windows.

### D6. Recording the approved design

After approval, every frame is to be exported as a PNG to `docs/ui-design/`, one file per frame named after its artboard (`S01-riding.png`), each showing the light theme on the left and the dark theme on the right, as the frames are drawn (D1). `docs/ui-design/README.md` holds the artifact link, the approved version id, the approval date, and an index of frames. `docs/poc-spec.md` gets one line under milestone 3 pointing there. Milestone 4's proposal cites the README.

Done on 11 December 2026 without the PNG exports: the developer skipped them, so the README and the artifact link are the record.

## Risks / Trade-offs

- [The HTML frames look different from real WinUI controls] → D4 limits frames to stock controls, and the README states that approval covers layout, content, states and wording, not pixel parity.
- [Feedback rounds keep reopening the structure] → D2 settles the layout before the full set is drawn.
- [A state is missed and milestone 4 has to invent its look] → D3 is the checklist; task 2.6 checks every row against the frames before review.
- [The artifact link only works for the developer] → The PNG exports in the repository are the lasting record (D6).
- [The design suggests a feature outside the spec] → Not drawn; raised with the developer as a question instead (AGENTS.md, one purpose).

## Open Questions

- The spec's firewall hint fires after "N minutes" without a client. S11 shows the hint without a number; milestone 4 chooses N.
- Whether PNG exports can be taken from the artifact directly or need screenshots of each frame. Either gives the same files in `docs/ui-design/`.
