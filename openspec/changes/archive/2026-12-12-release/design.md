# Design

## Context

See proposal.md for why. What exists today, checked on 11 December 2026:

- **Publish works.** `dotnet publish src/OpenBikeClick.App -c Release -p:Version=9.8.7` gives a folder of 487 files, 172 MB, with no extra settings. `-p:Version` reaches the exe's file version and, through `AppServices.Version`, the Settings page and the first log row.
- **The version is fixed** in `OpenBikeClick.App.csproj` (`0.4.0`). There is no tag and no release yet.
- **Data folder:** settings and logs are in `%LocalAppData%\OpenBikeClick`.
- **Single instance** uses the Windows App SDK's `AppInstance`. It offers no documented name that an installer could check.
- **CI** runs on `windows-latest`. That image has Inno Setup 6.7.1 and the GitHub CLI preinstalled. `ci.yml` runs on pull requests and on `main`; the required checks are `build-test`, `commit-messages` and `pr-title`.
- **Licences of what the app ships** (30+ packages from `OpenBikeClick.deps.json`):
  - The .NET runtime, `CommunityToolkit.Mvvm`, WebView2 and the Windows App SDK packages contain their licence file.
  - The `Microsoft.Extensions.*` and `System.*` packages contain third-party notices, and some have no licence file of their own; they come from the .NET project.
  - The Windows SDK projection (`Microsoft.Windows.SDK.NET.Ref`) has only a licence link.
  - The Windows App SDK licence, section 3(b), requires that end users agree to terms that protect it at least as much as its own.

## Goals / Non-Goals

**Goals:**
- One script builds the installer, used the same way locally, in pull requests and for a release.
- Everything except the publishing step itself is exercised on every pull request.
- The release job has the only write permission.

**Non-Goals:**
- Reproducible builds, checksums or signatures of our own. GitHub shows a SHA-256 digest for each release asset.
- A smaller download through trimming. WinUI and trimming need separate testing.
- Testing the real upgrade between two published versions; there is only one version so far.

## Decisions

### D1. Inno Setup, with deviation D-7

The developer chose Inno Setup on 11 December 2026. Its licence allows use for any purpose and free redistribution, but it is not MIT, BSD or Apache-2.0, and its setup program is part of every installer. Deviation D-7 in `docs/poc-spec.md` allows it as a build tool only; nothing in `src/` references it. Its authors ask commercial users to buy a licence, which does not apply to this free project.

Alternatives:
- **Velopack** (MIT): no exception needed, but it is built around automatic updates (FR-28 excludes them), needs a library and a call in `Main`, has no wizard page for licence terms, and deletes its whole install folder on uninstall.
- **WiX**: MS-RL licence, and a fee for revenue-generating use of its binaries.
- **NSIS**: a similar licence exception, not preinstalled on the runner, and more script to write.

The scripts use the Inno Setup that is installed, version 6.3 or newer, instead of downloading a pinned one. A newer version on the runner could change behaviour; the check in D6 runs on every pull request and before every release.

### D2. The installer script

`installer/OpenBikeClick.iss`:

| Setting | Value | Why |
|---|---|---|
| `PrivilegesRequired` | `lowest` | Never asks for admin rights, also when an administrator runs it |
| `DefaultDirName` | `{localappdata}\Programs\OpenBikeClick` | The usual per-user place, and separate from the data folder. A fixed path also keeps the Windows Firewall rule valid after an upgrade. |
| `AppId` | one GUID, never changed | Makes a later installer an upgrade, with one entry in Windows Settings |
| `MinVersion` | `10.0.22000` | Windows 11 |
| `ArchitecturesAllowed`, `ArchitecturesInstallIn64BitMode` | `x64os` | The spec supports x64 only; Arm64 with emulation is untested |
| `AppMutex` | the app's mutex (D3) | Asks the user to close the running app |
| `CloseApplications` | `no` | Setup must not close the app during a ride |
| `LicenseFile` | generated (D4) | Licence page |
| Folder and program group pages | off | Nothing to configure; fewer steps |
| File flag `ignoreversion` | all files | Without it, installing an older version would keep newer files and mix the two |
| Last page | "Start OpenBikeClick" check box | First use |

Files that a newer version no longer ships stay until uninstall. They do no harm in a self-contained app, and deleting by wildcard in a folder that could be changed with `/DIR` is risky.

Uninstalling leaves `%LocalAppData%\OpenBikeClick` alone, so a reinstall finds the controller again. The README says where the folder is.

### D3. Detecting the running app

`Program.Main` creates a named mutex after it knows it is the first instance, and keeps it until the process ends. The name is a constant next to `InstanceKey` and is repeated in the `.iss` file; the check in D6 reads the name from the source file, so a difference fails it.

Alternative: Windows Restart Manager (`CloseApplications`), which needs no code. Rejected: it offers to close the app for the user, and the uninstaller does not use it.

### D4. Licence page and third-party notices

`installer/collect-licences.ps1` reads `OpenBikeClick.deps.json` from the publish folder and, for every `package` and `runtimepack` entry, finds the package in the NuGet cache. It writes into the publish folder:
- `LICENSE.txt`: the project's licence;
- `THIRD-PARTY-NOTICES.txt`: each package with version, licence, and the file that holds its text;
- `licences\<package>\`: the licence and notice files from the package.

Rules for a package without its own licence file:
- a licence expression of MIT, BSD or Apache-2.0 in its package metadata is accepted; packages of the .NET project point to the .NET runtime's licence file, which holds the same text;
- the Windows SDK projection is listed by name with its licence link (deviation D-6);
- anything else fails the build.

This also enforces the project's licence rule on what is really shipped, including indirect dependencies.

The licence page shows one generated text: the MIT licence, then one sentence saying that the app includes Microsoft components under their own terms, then the full Windows App SDK terms from the package. This is the plain reading of section 3(b); it is not legal advice.

### D5. Version

Versions follow [Semantic Versioning](https://semver.org/). `OpenBikeClick.App.csproj` holds the version of the next release as `<VersionPrefix>X.Y.Z</VersionPrefix>`, starting at `0.4.0`, the number the app showed before this change. Every build that is not a release is a pre-release of that version, which SemVer orders before it:

| Build | Version | Example |
|---|---|---|
| Local (`dotnet build`, `dotnet run`) | `X.Y.Z-dev` | `0.4.0-dev` |
| CI installer (`ci.yml`) | `X.Y.Z-dev.N`, N = the workflow's run number | `0.4.0-dev.57` |
| Release (`release.yml`) | `X.Y.Z` | `0.4.0` |

`.github/scripts/get-version.ps1` reads the version from the project and checks it:

- with `-Tag vX.Y.Z`, the tag must match `^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$` and equal the project's version, so a release cannot publish a number the code does not carry;
- without a tag, the tag `vX.Y.Z` must not exist yet on `origin`, so after a release the next pull request has to raise the version. Test builds then never claim to come before a version that is already out.

To release, a pull request sets the version to the number the developer chooses, if it is not already that, and the tag is made after it is merged.

Windows version fields take only numbers, so the installer's file version is `X.Y.Z` without the label; its displayed version, its file name and the app's own version keep the label.

Alternatives:

- Version from the tag only, with pull request builds as `0.0.0`: tried first and rejected by the developer on 11 December 2026, because the number says nothing about the build.
- Version from the last tag with `git describe`: no number to raise, but until the first tag every build would still be `0.0.0-…`.
- Computing the version from commit messages: another dependency, and the developer approves each tag anyway.

### D6. Build and check scripts

- `installer/build-installer.ps1 -Version <version>`, where the version is `X.Y.Z` or a SemVer pre-release such as `X.Y.Z-dev.57`: publishes to a clean folder, collects the licences, finds `ISCC.exe` (on `PATH` or in the default install folders) and writes `artifacts/OpenBikeClick-<version>-setup.exe`. Without Inno Setup it fails and says how to install it.
- `installer/test-installer.ps1 -Setup <path> -Version <version>`: runs the installer silently and checks, with a time limit on every process:
  1. Install: exit code 0; the exe has the expected version; shortcut, Windows app entry with the version, and licence files exist.
  2. Install again over it: still one Windows app entry, and a marker file in the data folder is kept.
  3. With the script holding the app's mutex: the installer and the uninstaller both stop and change nothing.
  4. Uninstall: folder, shortcut and entry are gone; the marker file is still there.

  The script refuses to run when OpenBikeClick is already installed or its data folder exists, so it cannot remove a developer's real installation or settings. On the development PC it therefore runs only in a clean Windows account; CI is its normal place.

The steps go into the existing `build-test` job, so the check is required without changing branch protection. The job gets a few minutes longer. The installer is uploaded as an artifact.

Starting the WinUI app on the runner is not attempted. The developer checks that (tasks, group 5).

### D7. Release workflow

`.github/workflows/release.yml`, on push of tags `v*`, with `contents: read` by default:

1. **`build`** (`windows-latest`): checkout with full history; version from the tag, which must equal the project's version (D5); check that `origin/main` contains the commit (`git merge-base --is-ancestor`); build and test as in CI; build and check the installer; upload it as an artifact.
2. **`publish`** (needs `build`, `contents: write`): download the artifact and run `gh release create <tag> --verify-tag --generate-notes` with the installer and a short fixed text on how to install.

The job with write access runs no project code. GitHub generates the notes from pull request titles, which are already Conventional Commits headers. The tag name reaches scripts through the environment, never by interpolation, as in `pr-title.yml`.

The release is published directly, not as a draft: the developer has already approved it by approving the tag.

## Verified

Checked on 11 December 2026. "CI" is the `build-test` run 48892179761, which built, installed, reinstalled and uninstalled `OpenBikeClick-0.4.0-dev.48-setup.exe`. "Laptop" is the developer's check on a second PC (tasks 5.1, 5.2), done with the earlier installer of version 0.0.0, which differs only in its version.

| Requirement | Result |
|---|---|
| Release from a version tag | Every step of the `build` job except the tag checks runs in CI and passed. The `publish` job has not run; it first runs on the first tag. |
| Invalid tags publish nothing | `get-version.ps1`, run as GitHub runs the step, rejects `v1.2`, `v1.2.3-beta`, `1.2.3`, `v01.2.3`, `V0.4.0`, an empty tag and a tag with a line break, and rejects `v0.4.1` while the project is 0.4.0, naming both. The commit check passes for `origin/main` and fails for a commit outside it. Not yet seen in a real tag run. |
| Semantic version kept in the project | A local build has product version `0.4.0-dev`. In CI the installed exe and the Windows app entry show `0.4.0-dev.48`. `build-installer.ps1 -Version 0.4.0` gives an exe with product version `0.4.0`; the setup's file version is `0.4.0` in both cases. With the tag `v0.4.0` on a scratch remote, `get-version.ps1` fails and asks to raise the version. The Settings page reads the same version attribute but was not looked at with the new numbers. |
| Per-user installation without admin rights | CI installs into `%LocalAppData%\Programs\OpenBikeClick` with a Start menu shortcut. On the laptop the installation worked and Y and B shifted in MyWhoosh. The laptop account type and the list of windows were not reported. |
| Supported Windows only | Not checked: no Windows 10 or Arm64 PC. |
| Licence terms | The licence page holds the MIT licence and the full Windows App SDK terms; CI finds the licence files installed. Declining the terms was not tried. |
| Installing over an existing version | CI reinstalls over itself: one app entry, settings kept. A real upgrade between two versions was not checked (Non-Goals). |
| Running app | CI: with the app's mutex held, the installer and the uninstaller stop and change nothing; with a wrong mutex name in the `.iss`, this check failed as it should. Laptop: the installer asked to close the running app before going on. |
| Uninstalling | CI: app folder, shortcut and app entry are gone, the settings folder stays. The laptop uninstall worked. |
| No automatic updates | The change adds no network code. |

The installer is 44.9 MB; the app it installs is 172 MB.

## Risks / Trade-offs

- [The `publish` job runs for the first time on the first real tag] → Everything before it runs on each pull request. If `gh release create` fails, the job can be run again; nothing was published.
- [SmartScreen warns about the unsigned installer] → Accepted by the POC spec. The README and the release text say what to press.
- [Smart App Control, when on, blocks unsigned apps and offers no way past it] → The README says so. Only code signing would fix it, which is out of scope.
- [The Windows Firewall prompt needs an administrator to allow access] → This is how Windows works and is not new. The README mentions it; the app already shows a hint when MyWhoosh does not connect.
- [A NuGet update brings a package without a licence file] → The build fails with the package's name; the rule is then decided on purpose.
- [The download is large: 172 MB before compression] → Accepted; self-contained is required.

## Migration Plan

1. Merge the pull request. Nothing is published yet.
2. The developer chooses the version and approves the tag; the workflow publishes.
3. Rollback: delete the GitHub Release and its tag. Users reinstall an older version with its installer (D2, `ignoreversion`).

## Open Questions

- **The first version number.** Recommended: `v0.4.0`, the number in the project (D5); it says the POC is complete but young. To release another number, the developer first changes it in a pull request.
