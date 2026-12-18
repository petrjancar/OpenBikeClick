using System.Globalization;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Obc.Windows;

namespace OpenBikeClick.ClickProbe;

/// <summary>
/// <c>serve</c>: runs the OBC server with mDNS and forwards the shift buttons next to the connect loop, prints server,
/// client and shift events, and ends with presses sent and dropped and the latency percentiles (design D11).
/// With <c>--map</c> a button sends the given OBC button ID instead of its usual action (change probe-button-map).
/// </summary>
internal sealed class ServeMonitor : IAsyncDisposable
{
    private readonly Lock _gate = new();
    private readonly ObcServer _server;
    private readonly ControllerSession _session;
    private readonly IReadOnlyDictionary<ClickV2Buttons, byte> _map;
    private readonly List<TimeSpan> _latencies = [];
    private readonly SortedDictionary<byte, (int Sent, int Dropped)> _presses = [];

    private ServeMonitor(ControllerSession session, int preferredPort, IReadOnlyDictionary<ClickV2Buttons, byte> map, RawDumpLogger dump)
    {
        _session = session;
        _map = map;
        _server = new ObcServer(new TcpObcListener(), new DnsServiceAdvertiser(), new ObcServerOptions { DeviceId = ObcDeviceId.ForThisPc(), PreferredPort = preferredPort }, TimeProvider.System);
        _server.Warning += (_, warning) => ProbeOutput.Line($"OBC warning: {warning}");
        _server.ClientConnected += (_, client) => ProbeOutput.Line($"OBC client connected from {client.RemoteEndPoint}");
        _server.ClientDisconnected += (_, client) => ProbeOutput.Line($"OBC client {client.RemoteEndPoint} disconnected: {client.Reason}");
        _server.AppInfoReceived += (_, info) => ProbeOutput.Line(
            $"OBC App Info: {info.AppId} {info.AppVersion}, buttons {(info.SupportsAllButtons ? "all" : string.Join(",", info.Buttons.Select(b => b.ToString("X2", CultureInfo.InvariantCulture))))}");
        _server.ButtonSent += OnSent;
        _server.ButtonDropped += OnDropped;
        _server.Traffic += (_, traffic) => dump.Comment($"obc {(traffic.Outgoing ? "out" : "in")} {Hex(traffic.Data)}");
        _session.ButtonChanged += OnButtonChanged;
        _session.StateChanged += OnStateChanged;
        _session.BatteryChanged += OnBatteryChanged;
        UpdateStatus();
    }

    public static async Task<ServeMonitor> StartAsync(ControllerSession session, int preferredPort, IReadOnlyDictionary<ClickV2Buttons, byte> map, RawDumpLogger dump, CancellationToken cancellationToken)
    {
        var monitor = new ServeMonitor(session, preferredPort, map, dump);
        var listening = await monitor._server.StartAsync(cancellationToken).ConfigureAwait(false);
        ProbeOutput.Line($"OBC server listening on port {listening.Port}, advertised as {ObcServiceInfo.Name} ({ObcServiceInfo.ServiceType})");
        if (map.Count > 0)
        {
            ProbeOutput.Line($"Mapped buttons: {string.Join(", ", map.Select(pair => $"{pair.Key} -> {Name(pair.Value)}"))}");
        }

        return monitor;
    }

    public void PrintSummary()
    {
        lock (_gate)
        {
            Console.WriteLine("  OBC presses:");
            if (_presses.Count == 0)
            {
                Console.WriteLine("    none");
            }

            foreach (var (button, (sent, dropped)) in _presses)
            {
                Console.WriteLine($"    {Name(button),-11} sent {sent}, dropped {dropped}");
            }

            if (_latencies.Count == 0)
            {
                Console.WriteLine("  latency: no messages sent");
                return;
            }

            var sorted = _latencies.Order().ToArray();
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  latency over {sorted.Length} message(s): p50 {ProbeOutput.Milliseconds(Percentile(sorted, 50))}, p95 {ProbeOutput.Milliseconds(Percentile(sorted, 95))}, max {ProbeOutput.Milliseconds(sorted[^1])}"));
        }
    }

    public async ValueTask DisposeAsync()
    {
        _session.ButtonChanged -= OnButtonChanged;
        _session.StateChanged -= OnStateChanged;
        _session.BatteryChanged -= OnBatteryChanged;
        await _server.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Nearest-rank percentile of sorted values.</summary>
    private static TimeSpan Percentile(TimeSpan[] sorted, int percent) =>
        sorted[Math.Clamp((int)Math.Ceiling(percent / 100.0 * sorted.Length) - 1, 0, sorted.Length - 1)];

    private static string Name(byte button) => button switch
    {
        ObcButtons.ShiftUp => "shift up",
        ObcButtons.ShiftDown => "shift down",
        ObcButtons.SteerLeft => "steer left",
        ObcButtons.SteerRight => "steer right",
        _ => $"0x{button:X2}",
    };

    private static string Hex(byte[] data) => Convert.ToHexString(data).Chunk(2).Select(pair => new string(pair)).Aggregate((a, b) => a + " " + b);

    private static string Value(bool pressed) => pressed ? "pressed" : "released";

    /// <summary>Like <see cref="ButtonForwarder"/>, except that a mapped button sends its mapped ID only.</summary>
    private void OnButtonChanged(object? sender, ControllerButtonEvent buttonEvent)
    {
        byte? button = _map.TryGetValue(buttonEvent.Event.Button, out var mapped) ? mapped : ButtonForwarder.ButtonFor(buttonEvent.Action);
        if (button is { } id)
        {
            _server.SendButton(id, buttonEvent.Event.Kind == ButtonEventKind.Press, buttonEvent.ReceivedTimestamp);
        }
    }

    private void OnStateChanged(object? sender, ControllerSessionState state) => UpdateStatus();

    private void OnBatteryChanged(object? sender, int percent) => UpdateStatus();

    private void UpdateStatus() =>
        _server.SetControllerStatus(_session.BatteryPercent, _session.State is ControllerSessionState.Ready or ControllerSessionState.HandshakeFailed);

    private void OnSent(object? sender, ObcButtonSent sent)
    {
        lock (_gate)
        {
            _latencies.Add(sent.Latency);
            if (sent.Pressed)
            {
                var counts = _presses.GetValueOrDefault(sent.Button);
                _presses[sent.Button] = (counts.Sent + 1, counts.Dropped);
            }
        }

        ProbeOutput.Line($"  -> sent {Name(sent.Button)} {Value(sent.Pressed)} in {ProbeOutput.Milliseconds(sent.Latency)}");
    }

    private void OnDropped(object? sender, ObcButtonDropped dropped)
    {
        if (dropped.Pressed)
        {
            lock (_gate)
            {
                var counts = _presses.GetValueOrDefault(dropped.Button);
                _presses[dropped.Button] = (counts.Sent, counts.Dropped + 1);
            }
        }

        ProbeOutput.Line($"  -> dropped {Name(dropped.Button)} {Value(dropped.Pressed)}: {dropped.Reason}");
    }
}
