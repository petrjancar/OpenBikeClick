using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Controllers.WinRt;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.ClickProbe;

/// <summary>
/// <c>connect</c>: connects, lists the GATT table, performs the handshake and prints decoded events.
/// After a disconnect it waits for the next advertisement and reconnects, so one run measures idle
/// drops and wake-up times. This is a diagnostic loop, not the app's reconnection logic.
/// <c>serve</c> runs the same loop with the OBC server next to it (<see cref="ServeMonitor"/>).
/// </summary>
internal static class ConnectCommand
{
    private static readonly TimeSpan IdentifyTimeout = TimeSpan.FromSeconds(30);
    private const int MaxConsecutiveFailures = 3;

    public static async Task<int> RunAsync(ProbeArguments arguments, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromMinutes(arguments.Minutes));
        var token = limit.Token;
        var address = BluetoothAddress.Format(arguments.Address);

        using var transport = new WinRtControllerTransport();

        ProbeOutput.Line($"Waiting for {address} to advertise. Press a button on it to wake it.");
        var controller = await IdentifyAsync(transport, arguments.Address, token).ConfigureAwait(false);
        if (controller is null)
        {
            ProbeOutput.Line(ControllerSession.NotFoundMessage);
            return 2;
        }

        var identity = controller.Identity;
        ProbeOutput.Line($"Found {identity.DisplayName} (device type 0x{identity.DeviceType:X2}), RSSI {controller.Rssi} dBm, name: {controller.LocalName ?? "(none)"}");
        var serve = arguments.Command == ProbeCommand.Serve;
        if (!identity.IsSupported)
        {
            if (serve)
            {
                ProbeOutput.Line("This controller is not supported by OpenBikeClick; serve needs the right-hand Click V2.");
                return 2;
            }

            ProbeOutput.Line("This controller is not supported by OpenBikeClick; connecting for diagnostics only.");
        }

        using var file = arguments.Dump ? ProbeOutput.CreateCaptureFile(ProbeOutput.Label(identity)) : null;
        var dump = new RawDumpLogger(arguments.Dump, file is null ? [Console.Out] : [Console.Out, file]);
        dump.Comment($"ClickProbe {(serve ? "serve" : "connect")} --handshake {arguments.Handshake.ToString().ToLowerInvariant()}" +
            (arguments.ResetAfterSeconds is { } reset ? $" --reset-after {reset}" : string.Empty) +
            (arguments.FastLink ? " --fast-link" : string.Empty) + (serve ? $" --port {arguments.Port}" : string.Empty) +
            string.Concat(arguments.Map.Select(pair => $" --map {pair.Key}={pair.Value:X2}")) + $" --minutes {arguments.Minutes}");
        dump.Comment($"controller: {identity.DisplayName} (device type 0x{identity.DeviceType:X2})");

        var options = new ControllerSessionOptions
        {
            Handshake = arguments.Handshake,
            AdvertisementTimeout = TimeSpan.FromMinutes(arguments.Minutes),
            ResetAfterIdle = arguments.ResetAfterSeconds is { } seconds ? TimeSpan.FromSeconds(seconds) : null,
            FastLink = arguments.FastLink,
        };

        await using var session = new ControllerSession(transport, TimeProvider.System, options);
        var monitor = new SessionMonitor(session, dump);
        await using var server = serve ? await ServeMonitor.StartAsync(session, arguments.Port, arguments.Map, dump, token).ConfigureAwait(false) : null;

        var failures = 0;
        var servicesPrinted = false;
        while (!token.IsCancellationRequested)
        {
            var disconnected = monitor.NextDisconnect();
            ConnectResult result;
            try
            {
                result = await session.ConnectAsync(arguments.Address, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (!servicesPrinted && session.Services.Count > 0)
            {
                PrintServices(session.Services);
                servicesPrinted = true;
            }

            if (!result.IsConnected)
            {
                ProbeOutput.Line(result.Message);
                if (result.Outcome == ConnectOutcome.ConnectFailed && ++failures >= MaxConsecutiveFailures)
                {
                    ProbeOutput.Line($"Giving up after {failures} failed connection attempts.");
                    break;
                }

                continue;
            }

            failures = 0;
            ProbeOutput.Line($"Battery: {(session.BatteryPercent is { } percent ? $"{percent} %" : "unknown")}, firmware: {session.FirmwareRevision ?? "unknown"}");
            var fastLink = session.FastLinkGranted switch
            {
                true => "fast link granted",
                false => "fast link refused",
                null => "fast link not requested",
            };
            var interval = $"Connection interval: {ProbeOutput.Milliseconds(session.ConnectionInterval)} ({fastLink})";
            ProbeOutput.Line(interval);
            dump.Comment(interval);
            var reply = result.ReceivedBytes.Length > 0 ? RawDumpFormat.ToHex(result.ReceivedBytes) : "nothing";
            if (result.Outcome == ConnectOutcome.Ready)
            {
                ProbeOutput.Line($"Handshake answered ({reply}). Ready: press buttons.");
            }
            else
            {
                ProbeOutput.Line($"{result.Message}; received: {reply}. Still listening: messages are decoded and dumped.");
            }

            try
            {
                await disconnected.WaitAsync(token).ConfigureAwait(false);
                ProbeOutput.Line("Waiting for the controller to advertise again (press a button to wake it).");
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        await session.DisconnectAsync().ConfigureAwait(false);
        monitor.PrintSummary();
        server?.PrintSummary();
        return 0;
    }

    private static async Task<DiscoveredController?> IdentifyAsync(IControllerTransport transport, ulong address, CancellationToken cancellationToken)
    {
        using var scanner = new ControllerScanner(transport, TimeProvider.System);
        var found = new TaskCompletionSource<DiscoveredController>(TaskCreationOptions.RunContinuationsAsynchronously);
        scanner.ControllerSeen += (_, controller) =>
        {
            if (controller.Address == address)
            {
                found.TrySetResult(controller);
            }
        };

        scanner.Start();
        try
        {
            return await found.Task.WaitAsync(IdentifyTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            return null;
        }
        finally
        {
            scanner.Stop();
        }
    }

    private static void PrintServices(IReadOnlyList<GattServiceInfo> services)
    {
        ProbeOutput.Line("GATT services:");
        foreach (var service in services)
        {
            Console.WriteLine($"    service {service.Uuid}  {ProbeOutput.NameOf(service.Uuid)}");
            foreach (var characteristic in service.Characteristics)
            {
                Console.WriteLine($"      characteristic {characteristic.Uuid}  {ProbeOutput.NameOf(characteristic.Uuid)}  [{ProbeOutput.Describe(characteristic.Properties)}]");
            }
        }
    }

    /// <summary>Prints session events and keeps the counts for the summary.</summary>
    private sealed class SessionMonitor
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<ClickV2Buttons, int> _presses = [];
        private TaskCompletionSource _disconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private DateTimeOffset? _lastButtonMessage;
        private DateTimeOffset? _readyAt;
        private DateTimeOffset? _lastDrop;
        private TimeSpan? _sinceLastButtonMessage;
        private int _drops;
        private int _resets;

        public SessionMonitor(ControllerSession session, RawDumpLogger dump)
        {
            session.RawTraffic += (_, record) => dump.Log(record);
            session.StateChanged += OnStateChanged;
            session.MessageReceived += OnMessage;
            session.ButtonChanged += OnButton;
            session.BatteryChanged += (_, percent) => ProbeOutput.Line($"Battery {percent} %");
            session.ConnectionIntervalChanged += (_, interval) =>
            {
                var text = $"Connection interval changed to {ProbeOutput.Milliseconds(interval)}";
                ProbeOutput.Line(text);
                dump.Comment(text);
            };
            session.Disconnected += OnDisconnected;
            session.IdleResetSent += (_, at) =>
            {
                lock (_gate)
                {
                    _resets++;
                }

                ProbeOutput.Line(at, $"Sent reset after {Idle(at)}");
            };
        }

        public Task NextDisconnect()
        {
            lock (_gate)
            {
                _disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                return _disconnected.Task;
            }
        }

        public void PrintSummary()
        {
            Console.WriteLine();
            Console.WriteLine("Summary:");
            lock (_gate)
            {
                foreach (var (button, count) in _presses.OrderBy(p => p.Key))
                {
                    Console.WriteLine($"  {button,-5} pressed {count} time(s) -> {Action(ButtonAssignment.ActionFor(button))}");
                }

                Console.WriteLine($"  link drops: {_drops}, idle resets sent: {_resets}");
            }
        }

        private static string Action(ButtonAction action) => action switch
        {
            ButtonAction.ShiftUp => "shift up",
            ButtonAction.ShiftDown => "shift down",
            ButtonAction.SteerLeft => "steer left",
            ButtonAction.SteerRight => "steer right",
            _ => "no action",
        };

        /// <summary>Idle time: since the last button message, or since the connect when that came later.</summary>
        private string Idle(DateTimeOffset now)
        {
            lock (_gate)
            {
                return (_lastButtonMessage, _readyAt) switch
                {
                    ({ } button, { } ready) when button >= ready => $"{ProbeOutput.Seconds(now - button)} without a button message",
                    (_, { } ready) => $"{ProbeOutput.Seconds(now - ready)} without a button message since the connect",
                    _ => "an unknown idle time",
                };
            }
        }

        private void OnStateChanged(object? sender, ControllerSessionState state)
        {
            switch (state)
            {
                case ControllerSessionState.Connecting:
                    DateTimeOffset? drop;
                    lock (_gate)
                    {
                        drop = _lastDrop;
                    }

                    ProbeOutput.Line(drop is { } at
                        ? $"Controller advertising again {ProbeOutput.Seconds(DateTimeOffset.UtcNow - at)} after the drop; connecting"
                        : "Connecting");
                    break;

                case ControllerSessionState.Handshaking:
                    ProbeOutput.Line("Subscribed; sending handshake");
                    break;

                case ControllerSessionState.Ready or ControllerSessionState.HandshakeFailed:
                    lock (_gate)
                    {
                        _readyAt = DateTimeOffset.UtcNow;
                    }

                    break;
            }
        }

        private void OnMessage(object? sender, ReceivedMessage received)
        {
            var hex = RawDumpFormat.ToHex(received.Data);
            switch (received.Message)
            {
                case ButtonStateMessage:
                    lock (_gate)
                    {
                        _sinceLastButtonMessage = _lastButtonMessage is { } last ? received.ReceivedAt - last : null;
                        _lastButtonMessage = received.ReceivedAt;
                    }

                    break;

                case BatteryMessage:
                    break;

                case IdleMessage:
                    ProbeOutput.Line(received.ReceivedAt, $"Idle message ({hex})");
                    break;

                case VendorMessage vendor:
                    ProbeOutput.Line(received.ReceivedAt, $"Vendor message 0x{vendor.SubType:X2} ({hex})");
                    break;

                case UnknownMessage unknown:
                    ProbeOutput.Line(received.ReceivedAt, $"Unknown message 0x{unknown.Opcode:X2} ({hex})");
                    break;

                case MalformedMessage malformed:
                    ProbeOutput.Line(received.ReceivedAt, $"Ignored malformed message, {malformed.Reason} ({hex})");
                    break;
            }
        }

        private void OnButton(object? sender, ControllerButtonEvent buttonEvent)
        {
            var (button, kind, at) = buttonEvent.Event;
            TimeSpan? since;
            lock (_gate)
            {
                since = _sinceLastButtonMessage;
                if (kind == ButtonEventKind.Press)
                {
                    _presses[button] = _presses.GetValueOrDefault(button) + 1;
                }
            }

            var gap = since is { } span ? $"  (+{ProbeOutput.Seconds(span)} since the previous button message)" : string.Empty;
            var text = kind == ButtonEventKind.Press
                ? $"{button} pressed -> {Action(buttonEvent.Action)}{gap}"
                : $"{button} released{gap}";
            ProbeOutput.Line(at, text);
        }

        private void OnDisconnected(object? sender, DateTimeOffset at)
        {
            var idle = Idle(at);
            lock (_gate)
            {
                _drops++;
                _lastDrop = at;
                _disconnected.TrySetResult();
            }

            ProbeOutput.Line(at, $"Disconnected: link dropped after {idle}");
        }
    }
}
