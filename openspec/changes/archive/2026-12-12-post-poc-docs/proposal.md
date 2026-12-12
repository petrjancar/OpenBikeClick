# Proposal

## Why

Release v0.4.0 completed the proof of concept, and the developer has started a post-POC phase. The docs still describe a POC: `AGENTS.md` forbids any feature outside `docs/poc-spec.md`, and `openspec/config.yaml` names that document as the requirements reference. The README mixes what riders need with build instructions, and it has no screenshot. The next changes (Dependabot, a link to GitHub in About, a notice of new releases) need these rules settled first.

## What Changes

- **README.md for riders**, laid out like petrjancar/WinParted's: what the app does, a screenshot in light mode, download and install, connect, update and uninstall, limitations, where settings and logs are, and links to the licence and to CONTRIBUTING.md.
- **New CONTRIBUTING.md for developers**: build, run, tests and coverage, the installer, releasing, the developer tools, the project layout and how work is planned with OpenSpec. It becomes the one place for these commands; `AGENTS.md` links to it.
- **Screenshot script** `docs/images/make-screenshots.ps1`: captures the running app's window as `screenshot-light.png` (or `screenshot-dark.png`, which the README does not use yet). The developer takes the pictures, because the Status page only shows its real state with the Click V2 and MyWhoosh connected.
- **Post-POC rules:**
  - `docs/poc-spec.md` gets a note that the POC was completed with v0.4.0. It stays as the record of the POC, and its Deviations stay in force.
  - `AGENTS.md`: the "One purpose" rule becomes "Agreed scope": build only what a change the developer approved describes, and stop and ask otherwise. The introduction no longer calls the app a proof of concept. The layout lists the new files.
  - `openspec/config.yaml`: `openspec/specs/` is the reference for what the app does; `docs/poc-spec.md` is quoted only where its IDs still apply.
- **BREAKING** for agents only: a feature that the POC excluded, such as an update notice, is no longer refused for that reason alone; it needs an approved change like any other.

## Capabilities

### New Capabilities

None. The change touches only documentation and a screenshot script, so it sets `skip_specs: true`.

### Modified Capabilities

None.

## Impact

- `README.md` (rewritten), `CONTRIBUTING.md` (new), `docs/images/` (new: script and one PNG file).
- `AGENTS.md`, `docs/poc-spec.md` (note at the top), `openspec/config.yaml`.
- No change to the app, the tests, CI or the release workflow.
