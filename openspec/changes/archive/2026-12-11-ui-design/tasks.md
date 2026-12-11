# Tasks

## 1. Layout options (design D2)

- [x] 1.1 Create the Design artifact "OpenBikeClick UI" from the account's Design type. Draw layouts A and B (D2) as frames of the whole window in light theme, in state S1: controller ready with name, side and battery; MyWhoosh connected with app id and version; a live log with shift up and shift down rows, timestamps and latency. Use only the controls in D4. Verify both frames show every field FR-23 lists.
- [x] 1.2 Developer step: open the artifact, pick layout A or B (or say what to combine), and send any first comments on content or wording.

## 2. Full design in the chosen layout (design D3, D4, D5)

- [x] 2.1 Draw the status screen frames S1–S14 in light theme. Use the error table's and Core's wording exactly; propose wording for S3, S7, S8 and S11. Draw S1 a second time at the minimum width of 640.
- [x] 2.2 Draw the device list frames L1–L3 in light theme: only right-hand Click V2 units listed, name and address, the saved unit marked, Connect and Forget, and the empty-scan hint.
- [x] 2.3 Draw the settings frame T1 in light theme: the raw BLE dump switch, the log folder path as read-only text, and the app version. Nothing else (D5).
- [x] 2.4 Draw the dark version of every frame, next to its light version.
- [x] 2.5 Check the artifact against D3: every row has a light and a dark frame with its id and caption, every error message matches the spec's error table word for word, only D4 controls are used, and nothing outside the spec is drawn. Fix any gap before review.

## 3. Review and approval (developer steps)

- [x] 3.1 Developer step: review every frame and send feedback by frame id. Each round, the agent changes the artifact and lists what changed by frame id; repeat until the developer has no more changes. A request that would add a feature outside the spec is answered with a question, not drawn.
- [x] 3.2 Developer step: explicitly approve the design in chat ("approved"). Record the approval date and the artifact's version id at that moment.

## 4. Record the approved design (design D6)

- [x] 4.1 (skipped by the developer on 11 December 2026; the README and the artifact link are the record) Export every approved frame as a PNG to `docs/ui-design/`, one file per artboard named after it (`S01-riding.png`), light on the left and dark on the right. Verify there is one file per frame in D3, plus the narrow S1.
- [x] 4.2 Write `docs/ui-design/README.md`: the artifact link, the approved version id, the approval date, an index of frames (id, state, file names), and a note that approval covers layout, content, states, wording and theme, not pixel parity. Add one line under milestone 3 in `docs/poc-spec.md` pointing to it. Commit as `docs: add the approved ui design`.

## 5. Pull request

- [x] 5.1 Push the branch `docs/ui-design` and open the PR titled `docs: add the approved ui design`; verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive ui-design --skip-specs` as the last commit of the PR (`docs(openspec): archive ui-design`), before it is merged.
- Developer step: merge the PR on GitHub with a merge commit, after the archive commit is in.
