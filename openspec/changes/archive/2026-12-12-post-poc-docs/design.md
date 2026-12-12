# Design

## Context

See proposal.md for why. What exists today, checked on 12 December 2026:

- **README.md** covers status, install, connect, building from source and links to the docs. It has no picture.
- **AGENTS.md** holds the hard rules, the repository layout, the build, test and coverage commands, the OpenSpec workflow, git in brief and the stop points. Its "One purpose" rule ties every feature to `docs/poc-spec.md`.
- **docs/poc-spec.md** is the POC specification with its Deviations. D-6 and D-7 hold the licence exceptions that `AGENTS.md` and `installer/collect-licences.ps1` rely on.
- **docs/git-workflow.md** holds commits, branches, merging, the CI checks and releasing.
- **openspec/config.yaml** tells the planning agent that `docs/poc-spec.md` is the requirements reference, and asks specs to quote its FR and AC IDs.
- **WinParted** (same author, MIT) splits its docs into a rider-facing README with light and dark screenshots and a CONTRIBUTING.md. Its `docs/images/make-screenshots.ps1` starts the app in a sample mode and captures the window.
- **The app** has three pages: Status, Devices, Settings. It follows the Windows light or dark mode and has no theme setting and no sample mode.

## Goals / Non-Goals

**Goals:**
- A rider reads only README.md, from download to first shift.
- A contributor finds every command in one place, CONTRIBUTING.md, without duplicates that drift.
- Agents and the planning workflow follow the post-POC rules.

**Non-Goals:**
- Changing the app, for example a sample mode or a theme switch for screenshots.
- Rewriting `docs/poc-spec.md` beyond a note at the top, or moving its Deviations elsewhere.
- Rewriting `docs/git-workflow.md`.

## Decisions

### D1. README.md for riders

Sections, in this order, after WinParted:

1. Title, CI and licence badges, one sentence on what the app does.
2. The screenshot in light mode, the same for every reader (see D3).
3. **Features:** shift up with Y and down with B on the right-hand Click V2; MyWhoosh connects over OpenBikeControl while the trainer stays connected directly; reconnects by itself after the controller sleeps, the PC sleeps, Bluetooth goes off or MyWhoosh restarts; shows the state of both connections and an activity log.
4. **Download and install:** the current four steps, SmartScreen, Smart App Control and the firewall prompt.
5. **Connect:** the current three steps and the warning about pairing.
6. **Update and uninstall**, and where settings and logs are.
7. **Limitations:** only the right-hand Click V2 with the fixed assignment; only MyWhoosh; after about a minute without a press the controller sleeps and a press wakes it; it accepts one connection at a time.
8. **Privacy:** the app talks only to the controller over Bluetooth and to MyWhoosh on the local network.
9. **Problems:** the log folder, the Raw BLE dump setting, and where to report an issue.
10. **Contributing** (a link to CONTRIBUTING.md) and **Licence**, with the third-party notice.

Every label in the steps is checked against the app's XAML.

### D2. CONTRIBUTING.md for developers, and one place for commands

CONTRIBUTING.md holds: prerequisites; build, run and test; coverage as CI measures it; building the installer; releasing in short, with a link to the Releasing section of `docs/git-workflow.md`, which stays the full version; the console tools in `tools/`; the project layout; how work is planned with OpenSpec; and the list of docs (POC specification, git workflow, UI design, agent instructions).

`AGENTS.md` keeps `dotnet build -c Release` and `dotnet test -c Release`, which agents run all the time, and the header checks. The coverage commands move to CONTRIBUTING.md, and `AGENTS.md` links there.

Alternative: keep all commands in `AGENTS.md` and copy them. Rejected: two copies drift.

### D3. Screenshots taken by the developer, with a script

`docs/images/make-screenshots.ps1 -Theme light|dark` captures the window of the running OpenBikeClick and writes `docs/images/screenshot-<theme>.png`. It:

- fails with a clear message when the app is not running, or when the Windows app mode differs from `-Theme`, which it reads from `HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`, value `AppsUseLightTheme`;
- does not start, move or resize the app, and does not change any Windows setting;
- renders the window itself, so nothing behind it shows, and gives it Windows 11's rounded corners with a transparent outside. The capture code follows WinParted's script (MIT, same author), with attribution;
- takes `-OutDir` for trials, so a check does not overwrite the pictures.

The picture shows the Status page with the Click V2 and MyWhoosh connected, after a few shifts so that the activity log has rows. Only the developer can set that up. Only the light picture is committed and shown in the README. In dark mode the window's caption buttons (minimize, maximize, close) keep light-mode colours and are shorter than the title bar, so a dark picture would show that bug. It is fixed in its own change, after which a dark picture can be added with a `<picture>` element. The developer looks at the picture before it is committed, because they show the controller's Bluetooth address and may show the network address of MyWhoosh's PC.

Alternative: a sample mode in the app, as in WinParted. Rejected for this change: it is app code, with its own tests. It can come later if retaking pictures by hand becomes a burden.

### D4. Post-POC rules

`docs/poc-spec.md` gets a status note under its title: the POC was completed with v0.4.0 on 12 December 2026; the document is kept as the record of the POC; `openspec/specs/` describes what the app does now and new work is planned in OpenSpec changes; the Deviations, including the licence exceptions D-6 and D-7, still apply. The rest of the document is unchanged.

`AGENTS.md`:

- The introduction describes the app without "proof of concept" and says that the POC ended with v0.4.0.
- "Requirements, scope and milestones" becomes: `openspec/specs/` for what is built, the approved change for what is being built, and `docs/poc-spec.md` as the POC record whose Deviations still apply.
- **One purpose** becomes **Agreed scope**: build only what an OpenSpec change the developer approved describes; if a task seems to need more, stop and ask.
- The layout lists `CONTRIBUTING.md` and `docs/images/`.

`openspec/config.yaml`:

- context: `openspec/specs/` is the reference for what the app does; `docs/poc-spec.md` records the POC and its Deviations still apply;
- the specs rule quotes FR, AC and test scenario IDs from `docs/poc-spec.md` only where they apply.

### D5. Commits

One commit per task group: post-POC rules (`docs`), CONTRIBUTING.md (`docs`), the screenshot script (`docs`), the picture with the README (`docs`). The branch is `docs/post-poc-docs`.

## Risks / Trade-offs

- [The pictures age when the UI changes] → The script makes retaking them a minute's work, and CONTRIBUTING.md says when to do it.
- [A screenshot shows something private, such as a network address] → The developer checks the picture before it is committed.
- [Agents read only AGENTS.md and miss commands that moved] → `AGENTS.md` keeps the commands agents use daily and links to CONTRIBUTING.md for the rest.
- [The "Agreed scope" rule is looser than "One purpose"] → Every feature still needs a change the developer approved, so nothing is built unasked.
