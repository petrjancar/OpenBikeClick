# OpenBikeClick

OpenBikeClick is a Windows 11 desktop app that turns presses on a Zwift Click V2 controller into virtual gear shifts in MyWhoosh. It reads the controller over Bluetooth LE and passes shift up and shift down to MyWhoosh through the [OpenBikeControl](https://github.com/OpenBikeControl/openbikecontrol-protocol) protocol. Your smart trainer stays connected directly to MyWhoosh; the app only adds the controller.

## Status

Proof of concept. It supports one controller: the right-hand unit of the Zwift Click V2 (Y shifts up, B shifts down).

## Install

You need Windows 11 (x64) with Bluetooth LE. Nothing else has to be installed, and no admin rights are needed.

1. Download `OpenBikeClick-X.Y.Z-setup.exe` from the [latest release](https://github.com/petrjancar/OpenBikeClick/releases/latest) and run it.
2. The installer is not signed, so Windows SmartScreen may warn about it. Choose **More info**, then **Run anyway**. If Smart App Control is on in Windows Security, it blocks the app and offers no way around it.
3. Accept the licence terms, choose **Next** and then **Install**. The app is then in the Start menu as **OpenBikeClick**.
4. When the app starts for the first time, Windows Firewall may ask about network access. Allow **private networks**, so that MyWhoosh can find the app. Windows may ask for an administrator here.

**Update:** close the app and run the installer of the new version. Your settings are kept. The app does not look for new versions itself.

**Uninstall:** Windows Settings, Apps, Installed apps, OpenBikeClick. Settings and logs stay in `%LocalAppData%\OpenBikeClick`; delete that folder if you do not want them.

## Connect

1. Open the app and go to **Devices**. Press **Scan**, then press any button on the right-hand Click V2 to wake it.
2. Press **Connect** next to it. The app remembers it and reconnects by itself from then on.
3. Open MyWhoosh. On its device pairing screen, press the button that searches for OpenBikeControl devices; when MyWhoosh finds OpenBikeClick and asks whether to connect, answer yes. MyWhoosh asks for this each time it starts. The **Status** page shows when it has connected.

Do not pair the controller in Windows, MyWhoosh, Zwift or Zwift Companion: it accepts one connection at a time.

Settings are stored in `%LocalAppData%\OpenBikeClick\settings.json`. Logs are written to `%LocalAppData%\OpenBikeClick\logs`, one file per day, kept for 7 days.

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, in PowerShell 7:

```powershell
dotnet run --project src/OpenBikeClick.App -c Release
```

To build the installer, also install [Inno Setup](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`):

```powershell
pwsh installer/build-installer.ps1 -Version 1.2.3
```

It is written to `artifacts/OpenBikeClick-1.2.3-setup.exe`.

## Documentation

- [POC specification](docs/poc-spec.md): scope, requirements, acceptance criteria and milestones
- [Git workflow](docs/git-workflow.md): commit messages, branches and how pull requests are merged
- [Agent instructions](AGENTS.md): rules for coding agents working in this repository

Work is planned and tracked with [OpenSpec](https://github.com/Fission-AI/OpenSpec) in [openspec/](openspec/).

## Licence

[MIT](LICENSE). The app ships third-party components under their own licences, listed in `THIRD-PARTY-NOTICES.txt` in its folder. The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php).
