# OpenBikeClick

OpenBikeClick is a Windows 11 desktop app that turns presses on a Zwift Click V2 controller into virtual gear shifts in MyWhoosh. It reads the controller over Bluetooth LE and passes shift up and shift down to MyWhoosh through the [OpenBikeControl](https://github.com/OpenBikeControl/openbikecontrol-protocol) protocol. Your smart trainer stays connected directly to MyWhoosh; the app only adds the controller.

## Status

Proof of concept, in development. There is no release yet.

The POC supports one controller: the right-hand unit of the Zwift Click V2 (Y shifts up, B shifts down).

## Run the app

You need Windows 11 (x64) with Bluetooth LE and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, in PowerShell:

```powershell
dotnet run --project src/OpenBikeClick.App -c Release
```

To build a self-contained copy that runs without the SDK:

```powershell
dotnet publish src/OpenBikeClick.App -c Release
```

Then start `src/OpenBikeClick.App/bin/Release/net10.0-windows10.0.26100.0/win-x64/publish/OpenBikeClick.exe`.

To connect:

1. Open the app and go to **Devices**. Press **Scan**, then press any button on the right-hand Click V2 to wake it.
2. Press **Connect** next to it. The app remembers it and reconnects by itself from then on.
3. Open MyWhoosh. On its device pairing screen, press the button that searches for OpenBikeControl devices; when MyWhoosh finds OpenBikeClick and asks whether to connect, answer yes. MyWhoosh asks for this each time it starts. The **Status** page shows when it has connected.

Do not pair the controller in Windows, MyWhoosh, Zwift or Zwift Companion: it accepts one connection at a time.

Settings are stored in `%LocalAppData%\OpenBikeClick\settings.json`. Logs are written to `%LocalAppData%\OpenBikeClick\logs`, one file per day, kept for 7 days.

## Documentation

- [POC specification](docs/poc-spec.md): scope, requirements, acceptance criteria and milestones
- [Git workflow](docs/git-workflow.md): commit messages, branches and how pull requests are merged
- [Agent instructions](AGENTS.md): rules for coding agents working in this repository

Work is planned and tracked with [OpenSpec](https://github.com/Fission-AI/OpenSpec) in [openspec/](openspec/).

## Licence

[MIT](LICENSE)
