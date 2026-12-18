## Context

See proposal.md - Why. The fixed assignment lives in Core: `ButtonAssignment.ActionFor(ClickV2Buttons)` returns a `ButtonAction` (`ShiftUp`, `ShiftDown`, `SteerLeft`, `SteerRight` or `None`). The window is a `NavigationView` in `MainWindow.xaml` with Status and Devices as menu items and Settings as a footer item. `MainWindow.Attach` creates one page per tag and shows one at a time. The window's minimum width is 640 effective pixels; there the pane shows icons only.

The developer approved the page on the design canvas on 18 December 2026, version `1797624805-76d7`. The controller drawing on the canvas was traced from two photos of the controller and corrected by the developer: the body is a square turned 45 degrees with rounded corners, a short tab at the bottom carries the + button, and a foot sits in the middle of each edge.

## Goals / Non-Goals

**Goals:**

- A rider sees at a glance what each button of the right-hand Click V2 does.
- The page cannot drift from what the app does.

**Non-Goals:**

- Choosing your own assignment. It needs more actions than MyWhoosh accepts today; the developer left it for a later change.
- Lighting up the button being pressed. Also left for a later change by the developer.
- The left-hand unit. The app does not support it.

## Decisions

### D1. "Buttons", below Status and Devices

The page is a third menu item, tagged `buttons`, after Devices. Its icon is a `PathIcon` drawn like the canvas: a circle with four dots placed like the four buttons. The developer chose the name on 18 December 2026. "Controller" was the alternative; it was not chosen because Devices is already where the controller is chosen and connected.

### D2. The labels come from the button assignment

A new `ButtonsViewModel` in the Presentation project has one row for each button of the right-hand unit: Y, Z, A, B and +. A row holds the button's letter, the action name and the detail line, and takes the action from `ButtonAssignment.ActionFor`. The page binds each label to the row of the button it points at, because the place of each button is fixed by the hardware.

| Action | Name | Detail |
|---|---|---|
| `ShiftUp` | Shift up | one gear per press |
| `ShiftDown` | Shift down | one gear per press |
| `SteerLeft` | Steer left | while held |
| `SteerRight` | Steer right | while held |
| `None` | No action | not used |

The detail line is "{letter} · {detail}", for example "Y · one gear per press".

The names follow the log's action names with a capital letter. A test runs over every `ButtonAction` value, so a new action without a name and a detail fails the build.

Alternative: write the labels into the XAML. Rejected: the page would go on showing the old assignment after a change to `ButtonAssignment`, and nothing would notice.

### D3. The drawing is XAML shapes copied from the canvas

The drawing is a 560 × 330 `Canvas` with the shapes of the approved artboard, in the same coordinates:

- four feet;
- the body, a rounded square turned 45 degrees, and the + tab;
- the status light;
- the button frame;
- four caps with their letters;
- the dot texture, as one `Path` whose geometry holds all the dots;
- the + sign;
- the five leader lines.

The labels are `TextBlock`s placed on the same canvas.

The controller is black, so the body keeps its dark colours in both themes. In the dark theme it gets a thin lighter outline so it stands out from the card. The leader lines and the label text use the theme's text brushes. The cap colours follow the real caps: blue Y, orange Z, green A, magenta B.

The canvas is our own work, so copying its shapes raises no licence question. The photos were only looked at, and nothing from them ships.

Alternative: an SVG file shown with `SvgImageSource`. Rejected: an SVG image cannot follow the theme, and its text cannot be bound.

### D4. The map shrinks in a narrow window

At the window's minimum width the card leaves about 496 effective pixels for the 560-pixel map. The map sits in a `Viewbox` with `StretchDirection="DownOnly"`. It keeps its size from about 690 pixels of window width up, and below that it shrinks as a whole, to about 89 % at the minimum. The labels then read at about 12.5 and 10.7 pixels.

Alternative: move the labels under the drawing in a narrow window. Rejected: a second layout to design and keep in step, for a page a rider reads once.

### D5. Screen readers read the labels, not the drawing

The drawing has the name "Right-hand Zwift Click V2 with the buttons Y, Z, A, B and +". Its shapes and the letters on the caps are hidden from UI Automation. The five labels follow in the order Y, Z, A, B, +, each read as its name and detail line, for example "Shift up, Y · one gear per press". The page needs no keyboard stops: nothing on it can be used.

### D6. Fixed texts

The heading is "Buttons". The line under it reads "What each button on the right-hand Zwift Click V2 does in MyWhoosh." The line under the card reads "The assignment is fixed. When the controller is asleep, the press that wakes it does not shift or steer." These texts are in the XAML, as on the other pages.

## Risks / Trade-offs

- The drawing is simplified: no shading, an even dot grid. → The developer approved it on the canvas. It is meant to match the flat Fluent look of the app.
- The page states behaviour MyWhoosh decides, such as "one gear per press". → It states what the app sends: one OBC press per physical press, and steering while held. What MyWhoosh does with it was checked in rides before this change.
- In the narrowest window the label text is smaller than the 14-pixel body text (D4). → The page is still readable there, and the default window is 1100 wide.
