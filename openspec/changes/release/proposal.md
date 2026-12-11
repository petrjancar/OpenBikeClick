# Proposal

## Why

The app works against real MyWhoosh, but the only way to get it is to install the .NET SDK and build it. FR-26 to FR-28 ask for an exe installer on GitHub Releases. They are the last requirements of the POC specification that are not built.

## What Changes

- **Installer:** one file, `OpenBikeClick-X.Y.Z-setup.exe`, made with Inno Setup (chosen by the developer). It:
  - installs the self-contained app for the current user, without admin rights;
  - adds a Start menu shortcut and registers an uninstaller;
  - shows the licence terms and asks the user to accept them, because the Windows App SDK licence requires it;
  - installs over an older version and keeps the settings and logs;
  - asks the user to close the app when it is running, both when installing and uninstalling.
- **Release on a version tag:** pushing `vX.Y.Z` makes CI build, test, package and publish a GitHub Release with the installer. A malformed tag, a commit that is not on `main` or a failed test publishes nothing.
- **Semantic versioning:** the project holds the version of the next release. Builds that are not releases are pre-releases of it, such as `0.4.0-dev`, and a release tag must equal it.
- **Third-party licence texts** are collected from the packages the app ships and installed with it. A shipped package without a known licence fails the build.
- **Installer check in CI:** every pull request builds the installer, installs it, installs it again over itself and uninstalls it on the runner. The installer is uploaded as an artifact, so it can be tried before a release exists.
- **Small app change:** the running app holds a named mutex, so the installer can tell that it is running.
- **Docs:**
  - README: how to install, with the SmartScreen and Smart App Control warnings;
  - `docs/git-workflow.md`: how to release;
  - `docs/poc-spec.md`: deviation D-7, which allows Inno Setup;
  - `AGENTS.md`: the licence rule and the repository layout, which still calls the app and the tools future work.
- **Not in this change:** automatic updates (FR-28), code signing, MSIX, the Microsoft Store, winget, desktop shortcut, autostart, and an Arm64 build.

## Capabilities

### New Capabilities
- `distribution`: how a user gets the app and removes it. It covers what a version tag publishes, the version the app shows, the per-user installer, installing over an older version, a running app, licence terms, uninstalling, and no automatic updates.

### Modified Capabilities

None. The Settings page already shows the app version (`status-ui`); only the source of the number changes.

## Impact

- **New files:** `installer/` (Inno Setup script and the PowerShell scripts that build and check the installer), `.github/workflows/release.yml`, and a script that reads the version from the tag.
- **Changed files:** `.github/workflows/ci.yml` (installer steps in `build-test`), `src/OpenBikeClick.App` (version, mutex), and the docs above.
- **Licences:** Inno Setup has its own permissive licence, similar to zlib, which is not on the project's list (MIT, BSD, Apache-2.0). Part of it ships inside the installer. Deviation D-7 allows it as a build tool. No NuGet package is added.
- **GitHub:** the release workflow gets write access to repository contents, in its publishing job only. Branch protection does not change.
- **Developer steps:**
  - approve installing Inno Setup on the development PC;
  - try the installer from the pull request on a second PC;
  - after the merge, choose and approve the first version tag.
