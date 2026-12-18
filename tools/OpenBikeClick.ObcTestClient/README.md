# ObcTestClient

ObcTestClient stands in for MyWhoosh. It connects to an OpenBikeControl device such as OpenBikeClick, sends App Info and prints everything the device sends, so the server can be tested without MyWhoosh.

Run it from the repository root:

```powershell
dotnet run --project tools/OpenBikeClick.ObcTestClient -c Release -- --help
```

## Usage

```powershell
dotnet run --project tools/OpenBikeClick.ObcTestClient -c Release
dotnet run --project tools/OpenBikeClick.ObcTestClient -c Release -- --host 192.168.1.54 --port 47811
```

| Option | Meaning |
|---|---|
| `--host H` | Connect to this address. Without it, the client looks for OpenBikeClick through mDNS for 5 s and connects to the first one it finds. |
| `--port P` | Server port, default 47811. Only with `--host`. |
| `--app-id X` | App id sent in App Info, default `obc-test-client`. |
| `--app-version V` | Version sent in App Info, default `1.0`. |
| `--buttons all\|01,02,18,19,…` | Buttons listed in App Info as hex ids, default `01,02,18,19` (shift up and down, steer left and right). `all` sends an empty list, which means all buttons. A list without `01` and `02`, such as `10`, makes the server warn that shifting is not supported; a list without `18` and `19`, such as `01,02`, makes it warn that steering is not supported. |
| `--minutes N` | Stop after N minutes (default 10). Ctrl+C stops earlier. |

## Output

Each line starts with a local timestamp:

- `Connected to …` and `Disconnected: …`, with the reason. After a drop or when no server is found, the client tries again 1 s later.
- Every message as hex, decoded: `01 02 01  shift down pressed`, `01 18 00  steer left released`, `02 5A 01  status: battery 90 %, controller connected`.
- Bytes it cannot read, as `unreadable`.

On exit, a summary lists for each button the press/release pairs, presses without a release and releases without a press. A press still open when a connection ends counts as a press without a release.

The exit code is 0, or 1 for an argument error.
