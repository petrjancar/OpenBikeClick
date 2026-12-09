# OpenBikeClick

OpenBikeClick is a Windows 11 desktop app that turns presses on a Zwift Click V2 controller into virtual gear shifts in MyWhoosh. It reads the controller over Bluetooth LE and passes shift up and shift down to MyWhoosh through the [OpenBikeControl](https://github.com/OpenBikeControl/openbikecontrol-protocol) protocol. Your smart trainer stays connected directly to MyWhoosh; the app only adds the controller.

## Status

Proof of concept, in development. There is no release yet.

The POC supports one controller: the right-hand unit of the Zwift Click V2 (Y shifts up, B shifts down).

## Documentation

- [POC specification](docs/poc-spec.md): scope, requirements, acceptance criteria and milestones
- [Git workflow](docs/git-workflow.md): commit messages, branches and how pull requests are merged
- [Agent instructions](AGENTS.md): rules for coding agents working in this repository

Work is planned and tracked with [OpenSpec](https://github.com/Fission-AI/OpenSpec) in [openspec/](openspec/).

## Licence

[MIT](LICENSE)
