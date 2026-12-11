# Proposal

## Why

Milestone 4 builds the WinUI 3 app, and the POC spec does not allow any UI code until the developer has approved a UI design (milestone 3, an approval gate). Milestones 1 and 2 are done, so the states the window must show are now known from working code: the controller session states, the controller's idle sleep, the OBC client and status messages, and the error table. Designing now, against those real states, keeps milestone 4 to implementing an agreed picture instead of inventing one.

## What Changes

- Design the OpenBikeClick window in Claude Design: a Design artifact, private to the developer, with one frame per screen and state.
- Cover what the spec asks for (FR-22 to FR-24, the error table, milestone 3):
  - the status screen: controller state, device name, model and battery; MyWhoosh state, the client's App ID and version; the live log of button events with timestamps and latency;
  - the device list with scan, connect and forget;
  - settings: the raw BLE dump switch;
  - every controller state, including the controller's idle sleep found in milestone 1, and every MyWhoosh state;
  - every error state in the spec's error table, with its suggested fix;
  - light and dark theme, Windows 11 Fluent with Mica.
- Start with two layout options for the window, let the developer pick one, then design every frame in the chosen layout.
- Iterate on the developer's feedback until the developer explicitly approves the design.
- Record the approved design in the repository: the artifact link and version, PNG exports of every frame in `docs/ui-design/`, and a short note in `docs/poc-spec.md` pointing to them. Milestone 4's change refers to this record.

Out of scope: any WinUI code, view models or Core changes (milestone 4), and anything the spec lists as out of scope (tray icon, autostart, onboarding, localisation). A design idea that would need a feature outside the spec is raised with the developer, not drawn in.

## Capabilities

### New Capabilities

None. This change produces a design and its record only; no system behaviour is specified or changed. The app's requirements, including "the layout follows the approved design" (FR-22), are written as specs in milestone 4. The change opts out of spec deltas (`skip_specs: true`) and is archived with `--skip-specs`.

### Modified Capabilities

None.

## Impact

- New files: `docs/ui-design/*.png` (exports of the approved frames) and `docs/ui-design/README.md` (link, version, approval date, frame index).
- `docs/poc-spec.md`: one line under milestone 3 pointing to `docs/ui-design/`.
- No code, dependency or CI change. The Claude Design artifact lives outside the repository and stays private to the developer; the PNG exports are the lasting record.
- Developer time: one pick between two layouts, then one or more review rounds until approval.
