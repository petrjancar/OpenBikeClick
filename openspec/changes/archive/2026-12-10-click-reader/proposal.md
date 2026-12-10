# Proposal

## Why

The Zwift Click protocol is the project's highest risk (docs/poc-spec.md, Risks): it is proprietary, only partly reverse-engineered, and nobody has confirmed whether the Click V2 needs the encrypted "RideOn" handshake known from Zwift Play. Until a real right-hand Click V2 has been read on Windows, every later milestone rests on an assumption. Milestone 1 settles this first, with a console tool and captured device data, before any server or UI work.

## What Changes

- Add `tools/OpenBikeClick.ClickProbe`, a console app that scans for Zwift controllers without Windows pairing, connects to one, lists its GATT services and characteristics, performs the handshake the controller needs, and prints decoded button events with timestamps. A raw dump mode logs every received notification as hex with its characteristic UUID, to the console and to a capture file.
- Add the verified Click V2 protocol to `OpenBikeClick.Core`:
  - classification of BLE advertisements into Zwift controller models and sides (right-hand Click V2 is the only supported one);
  - the handshake and message decoding as pure functions from bytes to values;
  - button events (press and release) for the right-hand unit, with Y as shift up, B as shift down and A, Z and + ignored;
  - a thin WinRT adapter behind `IControllerTransport` for scanning, connecting, subscribing and writing.
- Store the raw captures from the developer's hardware sessions as test fixtures and test the decoder against them.
- Record the verified protocol description (services, characteristics, handshake, encryption yes/no, message layout, button fields, how to tell the right-hand unit from the left-hand unit and other Zwift controllers) and the answer to whether the controller can be kept awake (FR-11).
- Remove the temporary "ignore exit code 8" setting for the unit test project, which now has tests; it stays only for the integration test project until milestone 2 gives it tests.

Out of scope: the OBC server and test client (milestone 2), automatic reconnection after controller sleep and PC resume (`connection-recovery`, later), persistence of the selected device (`settings`), and the WinUI app.

## Capabilities

### New Capabilities

- `controller-connection`: discovering Zwift controllers without pairing, identifying the right-hand Click V2 from advertisement data, connecting, performing the controller handshake, reading the battery level, and dumping raw BLE traffic for diagnosis.
- `button-input`: decoding Click V2 messages into button states, turning them into press and release events, and mapping the fixed button assignment (Y shift up, B shift down, others ignored) without lost, duplicated or auto-repeated presses.

### Modified Capabilities

None.

## Impact

- New project `tools/OpenBikeClick.ClickProbe` (console, added to `OpenBikeClick.slnx`).
- New code in `src/OpenBikeClick.Core` (controller and Click protocol namespaces) and the first real tests in `tests/OpenBikeClick.Core.Tests`, with capture fixtures; the Core coverage gate (at least 80 %) becomes effective.
- Possible new dependencies, only if the hardware shows they are needed: `Google.Protobuf` (BSD-3-Clause) for Click payloads; AES-GCM and ECDH come from the .NET base library.
- Developer time with the right-hand (and left-hand) Click V2 at the stop points described in the tasks.
