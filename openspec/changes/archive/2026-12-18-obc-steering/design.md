## Context

See proposal.md - Why. The findings are in the archived spike `openspec/changes/archive/2026-12-16-probe-button-map/design.md`, Findings: during a ride MyWhoosh 6.4.1.0 reacts only to `0x18` and `0x19`, steers for as long as the button is held, and lists both IDs in its App Info (`01`-`03`, `10`-`19`, `40`).

Today `ButtonAssignment` maps Y and B to a `ShiftAction`, `ShiftForwarder.ButtonFor` turns it into an OBC button ID, and `ActivityLog` writes "Y pressed → shift up". The probe's `serve` uses `ShiftForwarder.ButtonFor` for buttons without `--map`, so it follows the new assignment by itself.

## Goals / Non-Goals

**Goals:**

- Steer in MyWhoosh with Z and A, held as long as needed.

**Non-Goals:**

- Choosing the direction at a junction, the camera and other actions: MyWhoosh does not support them over OpenBikeControl yet. Simulated keys or mouse clicks are ruled out (decision of 16 December 2026).
- A setting to change the assignment. A page with the button map is a later backlog item.
- Haptic feedback.

## Decisions

### D1. Z steers left, A steers right

Z is the left button of the right-hand unit and A the right one. The spike's first run had them swapped, and the developer felt the sides were wrong.

### D2. One press and one release per hold

The button-input decoder already emits one press and one release however long a button is held. MyWhoosh steers until the release, so the app sends no repeats. A hold of 3 seconds is one press message and one release message, as for shifting.

Both steering buttons may be held at once. The app then sends both presses, and MyWhoosh decides what to do.

### D3. A warning when App Info leaves out steering

The developer decided on 18 December 2026 that a missing steering button warns the same way as a missing shift button. Today, when App Info lacks `0x01` or `0x02`, the server raises "MyWhoosh did not report shift support", and the window shows it in three places: a caution message bar with "Shifts are still sent.", the MyWhoosh card in the caution tone with "Reported buttons do not include shift up or shift down" in place of the port line, and the log row "App Info without shift buttons" with the reported button IDs.

Steering gets the same three, with its own words:

| Place | Steering missing | Both missing |
|---|---|---|
| Message bar | "MyWhoosh did not report steering support", "Steering is still sent." | the shifting bar, then the steering bar |
| MyWhoosh card | caution tone, "Reported buttons do not include steer left or steer right" | caution tone, "Reported buttons do not include shifting or steering" |
| Log | "App Info without steering buttons", "Buttons: …" | both rows |

Steering counts as reported when App Info lists both `0x18` and `0x19`, as shifting needs both `0x01` and `0x02`. Without App Info, or with a button count of 0, all buttons count as supported, so there is no warning. The steering warning is a second, separate warning, not a change of the shifting one, so a rider sees which of the two is missing.

Steering is still sent when it is not listed: a client that does not support it ignores the message, and the warning tells the rider why nothing happens.

### D4. Names say "button action", not "shift"

With steering, "shift" no longer describes every action. In a commit of its own, without changing behaviour, `ShiftAction` becomes `ButtonAction`, `ShiftForwarder` becomes `ButtonForwarder`, `ShiftSentEvent` and `ShiftDroppedEvent` become `ButtonSentEvent` and `ButtonDroppedEvent`, and `ActivityKind.Shift` becomes `ActivityKind.Sent`. Texts that are about shifting stay, such as "MyWhoosh did not report shift support".

Alternative: keep the names. Rejected because `ShiftAction.SteerLeft` would mislead the next reader, and the rename is mechanical.

### D5. Log wording

The event names the button and the action, as for shifting: "Z pressed → steer left", "A released → steer right". When the log cannot match a sent message to a press, it names the OBC action: "Steer left pressed". The test client prints "steer left" and "steer right" for `0x18` and `0x19`.

### D6. The window

Steering adds rows to the log and, when MyWhoosh does not list it, the warning of D3. The design canvas shows two steering rows in the sample log of the connected Status page, and the artboards "Status, MyWhoosh without steering" and "Status, MyWhoosh without shifting and steering" in both themes.

## Risks / Trade-offs

- [MyWhoosh drops steering from its App Info] -> The steering warning appears, and the presses are still sent. Shifting is not affected.
- [MyWhoosh keeps listing steering but stops reacting to it] -> The presses show as "Sent" and nothing happens, with no warning. The app cannot detect this.
- [The wake-up press] -> After about a minute the controller sleeps, and the press that wakes it is not passed on, as today for shifting. A rider who presses Z to wake it does not steer with that press.
- [A rider presses A or Z by mistake] -> They now steer briefly. Accepted: the developer asked for it, and the README says so.
