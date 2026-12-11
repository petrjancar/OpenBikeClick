# Tasks

## 1. Ground rules and the app (design D1, D3, D5)

- [x] 1.1 Add deviation D-7 to `docs/poc-spec.md`: Inno Setup is allowed as a build tool under its own licence, decided on 11 December 2026. Update the licence rule in `AGENTS.md` to name it. In the repository layout of `AGENTS.md`, list `src/OpenBikeClick.Presentation`, `src/OpenBikeClick.App`, the Presentation tests and `tools/`, and remove the sentence that calls them later work. Verify every folder in the layout exists, and that D-7 is linked from `AGENTS.md`.
- [x] 1.2 Set the app's version to `0.0.0-dev` in `OpenBikeClick.App.csproj`. Verify:
  - `dotnet build -c Release` has 0 warnings and `dotnet test -c Release` passes;
  - the built exe's product version starts with `0.0.0-dev`;
  - `dotnet publish src/OpenBikeClick.App -c Release -p:Version=1.2.3` gives an exe with product version `1.2.3`.
- [x] 1.3 Create the named mutex in `Program.Main`, in the first instance only, held until the process ends. Verify by starting the built app: PowerShell can open the mutex by name while the app runs, a second launch still activates the first window and exits, and the mutex is gone after the window is closed.

## 2. Installer (design D2, D4, D6; spec distribution)

- [x] 2.1 Developer step: approve installing Inno Setup on the development PC, then run `winget install JRSoftware.InnoSetup`. Send back its output, or "no"; without it, group 2 is verified only in CI.
- [x] 2.2 Add `installer/collect-licences.ps1` (design D4). Verify on a publish folder:
  - `THIRD-PARTY-NOTICES.txt` lists every `package` and `runtimepack` entry of `OpenBikeClick.deps.json`, and every file it names exists;
  - the licence page text holds the MIT licence and the full Windows App SDK terms;
  - with an invented package added to a copy of `deps.json`, the script fails and names it.
- [x] 2.3 Add `installer/OpenBikeClick.iss` and `installer/build-installer.ps1` (design D2, D6). Its output folder `artifacts/` is already ignored by Git. Verify `pwsh installer/build-installer.ps1 -Version 1.2.3` writes `artifacts/OpenBikeClick-1.2.3-setup.exe` with file version 1.2.3, and that the script fails with a clear message when Inno Setup is not found.
- [x] 2.4 Add `installer/test-installer.ps1` with the four checks of design D6 and the guard against an existing installation or data folder. Add steps to `build-test` in `ci.yml` that build the installer as version `0.0.0`, check it and upload it as the artifact `installer`. Verify:
  - on the development PC, where the data folder exists, the script refuses to run and changes nothing;
  - after the branch is pushed and a draft pull request is open, `build-test` passes and the artifact can be downloaded;
  - with the mutex name changed in the `.iss` file only, check 3 fails in a trial CI run; the trial commit is removed afterwards.

## 3. Release workflow (design D5, D7; spec distribution)

- [x] 3.1 Add `.github/scripts/get-release-version.ps1`. Verify it prints `1.2.3` for `v1.2.3`, and fails naming the expected form for `v1.2`, `v1.2.3-beta`, `1.2.3`, `v01.2.3` and an empty tag.
- [x] 3.2 Add `.github/workflows/release.yml` with the `build` and `publish` jobs of design D7. Verify:
  - only `publish` has `contents: write`, and it checks out and runs no project code;
  - every command of `build` except the tag checks also runs in `ci.yml`;
  - the commit check, run locally, passes for `origin/main` and fails for the branch's own last commit.

  The workflow itself first runs on the first version tag (Workflow follow-up).
- [x] 3.3 Switch to semantic versioning kept in the project (design D5), after the developer found the CI installer's `0.0.0` meaningless in task 5.1:
  - `OpenBikeClick.App.csproj`: `<VersionPrefix>0.4.0</VersionPrefix>` and `<VersionSuffix>dev</VersionSuffix>` in place of `<Version>0.0.0-dev</Version>`;
  - `build-installer.ps1`, `OpenBikeClick.iss` and `test-installer.ps1` accept a SemVer pre-release, with the numeric file version taken from it;
  - `.github/scripts/get-version.ps1` replaces `get-release-version.ps1`; `ci.yml` builds the installer as `X.Y.Z-dev.N`, and `release.yml` requires the tag to equal the project's version;
  - `docs/git-workflow.md`, `AGENTS.md` and the README follow.

  Verify:
  - `dotnet build -c Release` has 0 warnings, and the built exe's product version starts with `0.4.0-dev`;
  - `pwsh installer/build-installer.ps1 -Version 0.4.0-dev.7` writes `OpenBikeClick-0.4.0-dev.7-setup.exe` with file version 0.4.0, and `-Version 0.4.0` gives an exe with product version `0.4.0`; a malformed version fails;
  - `get-version.ps1` prints `0.4.0` without a tag and for `v0.4.0`, and fails naming both versions for `v0.4.1`; it still rejects the malformed tags of 3.1; with the version set to a released one in a scratch copy, it fails asking to raise it;
  - in CI, `build-test` passes with the installer `OpenBikeClick-0.4.0-dev.N-setup.exe`.

## 4. User and release docs (spec distribution)

- [x] 4.1 Rewrite the top of `README.md` for riders:
  - download and run the installer from the latest GitHub Release;
  - what to press at the SmartScreen warning, and that Smart App Control blocks the app;
  - allow private networks at the Windows Firewall prompt, which may need an administrator;
  - how to update and uninstall, and that settings and logs stay in `%LocalAppData%\OpenBikeClick`.

  Move building from source below it. Update "Status". Verify the steps against the installer from 2.4 in task 5.1.
- [x] 4.2 Add "Releasing" to `docs/git-workflow.md`: who approves the tag, the tag form, the commands to tag and push, what the workflow does, and how to withdraw a release. Update the `build-test` row of the CI checks table, and the workflow and script lists in `AGENTS.md`. Verify the named files and checks exist.

## 5. Developer checks (spec distribution)

- [x] 5.1 Developer step, clean PC. On the second laptop, with a user account without admin rights if you have one:
  1. Download the `installer` artifact from the pull request, unpack it and run the setup. Follow only the README.
  2. Note every window that appears, from SmartScreen to the last page. No admin prompt may appear before the app starts.
  3. Start the app from the Start menu. Connect the Click V2 and MyWhoosh, and shift with Y and B.

  Send back the list of windows, anything the README did not explain, and the day's log file.
- [x] 5.2 Developer step, upgrade and uninstall on the same laptop:
  1. With the app running, start the setup again: it must ask you to close the app, and the app must keep working. Press Cancel.
  2. Close the app and run the setup again. Start the app: it must reconnect the controller without Devices.
  3. With the app running, uninstall it in Windows Settings: it must ask you to close the app. Close it and continue.
  4. Check that the Start menu entry and the app in Windows Settings are gone, and that `%LocalAppData%\OpenBikeClick` is still there.

  Send back a note per step. A bug found here gets a regression check in `test-installer.ps1`, or a unit test, before its fix.

  Result, reported on 11 December 2026 for the installer of version 0.0.0: installing and uninstalling worked; with the app running, the installer asked to close it before going on; Y and B shift in MyWhoosh. The version `0.0.0` made no sense to the developer, which led to task 3.3. Not reported: the list of windows and the log.

## 6. Record and close

- [x] 6.1 Add a "Verified" section to this change's `design.md`: the results of 5.1 and 5.2 per requirement of the `distribution` spec, the installer's size, and what was not checked (Windows 10 and Arm64 refusal, a real upgrade between two versions, the `publish` job). Verify `openspec validate release --strict` passes.
- [x] 6.2 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.
  The fix of an unstable test, `test(connection-recovery): wait for the handshake timeout`, is the first commit of the branch, so every later commit has it; a commit made before it failed that test again in one run. The last run, after rebasing onto `fix(obc-server): close client connections without a reset`, passed for all thirteen commits, up to `docs(openspec): record what was verified`. Repeat it if code changes.
- [ ] 6.3 Mark the pull request `feat(distribution): add installer and releases` ready for review. Verify `build-test`, `commit-messages` and `pr-title` pass.

## Workflow follow-up

- Archive the change with `openspec archive release` as the last commit of the pull request (`docs(openspec): archive release`).
- Developer step: merge the pull request on GitHub with a merge commit.
- Developer step: choose the first version (recommended `v0.4.0`) and approve the tag. After it is pushed, check the `release` workflow run and the GitHub Release, then install from it on the second laptop and check the version on the Settings page.
