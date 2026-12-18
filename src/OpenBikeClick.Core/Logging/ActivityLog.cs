using System.Globalization;
using Microsoft.Extensions.Logging;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;

namespace OpenBikeClick.Core.Logging;

/// <summary>
/// Turns runtime events into log rows in the approved wording (docs/ui-design/README.md) and writes each
/// to an <see cref="ILogger"/> and to <see cref="EntryAdded"/> for the window (winui-app design D7).
/// </summary>
/// <remarks>
/// A shift row is written when the server reports the press sent or dropped, so it carries the latency or
/// the reason; the controller button that caused it is matched from the button event before it.
/// </remarks>
public sealed partial class ActivityLog(ILogger logger)
{
    public const string ControllerUnit = "Zwift Click V2 · right unit";
    public const string DroppedNoClient = "Dropped: MyWhoosh not connected";

    private readonly Lock _gate = new();
    private readonly Dictionary<(byte Button, bool Pressed), Queue<string>> _pendingButtons = [];
    private volatile bool _rawDump;
    private ControllerLinkState? _linkState;
    private ObcAppInfo? _appInfo;

    /// <summary>Raised for every entry, debug entries included, possibly on a background thread.</summary>
    public event EventHandler<ActivityEntry>? EntryAdded;

    /// <summary>Whether raw BLE records are logged; it can change at any time (FR-14).</summary>
    public bool RawDump
    {
        get => _rawDump;
        set => _rawDump = value;
    }

    /// <summary>Formats a latency as the log shows it, for example <c>1.2 ms</c>.</summary>
    public static string FormatLatency(TimeSpan latency) =>
        string.Create(CultureInfo.InvariantCulture, $"{latency.TotalMilliseconds:0.0} ms");

    /// <summary>Subscribes to a runtime's events.</summary>
    public void Attach(BridgeRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        runtime.Event += (_, runtimeEvent) => Handle(runtimeEvent);
    }

    /// <summary>Writes a row that does not come from the runtime, such as a settings warning.</summary>
    public void Add(ActivityEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Write(entry);
    }

    public void Handle(RuntimeEvent runtimeEvent)
    {
        ArgumentNullException.ThrowIfNull(runtimeEvent);
        foreach (var entry in Entries(runtimeEvent))
        {
            Write(entry);
        }
    }

    private static string Address(ulong? address) => address is { } a ? BluetoothAddress.Format(a) : "";

    private static string ActionName(ButtonAction action) => action switch
    {
        ButtonAction.ShiftUp => "shift up",
        ButtonAction.ShiftDown => "shift down",
        ButtonAction.SteerLeft => "steer left",
        ButtonAction.SteerRight => "steer right",
        _ => "",
    };

    private static string ObcButtonName(byte button, bool pressed)
    {
        var name = button switch
        {
            ObcButtons.ShiftUp => "Shift up",
            ObcButtons.ShiftDown => "Shift down",
            ObcButtons.SteerLeft => "Steer left",
            ObcButtons.SteerRight => "Steer right",
            _ => $"Button {button:X2}",
        };
        return $"{name} {(pressed ? "pressed" : "released")}";
    }

    private static string Buttons(IReadOnlyList<byte> buttons) =>
        buttons.Count == 0 ? "none" : string.Join(", ", buttons.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));

    private static string DropReason(string reason) =>
        reason == "no client connected" ? DroppedNoClient : $"Dropped: {reason}";

    private IEnumerable<ActivityEntry> Entries(RuntimeEvent e)
    {
        switch (e)
        {
            case LinkStateEvent link:
                ControllerLinkState? previous;
                lock (_gate)
                {
                    previous = _linkState;
                    _linkState = link.State;
                }

                switch (link.State)
                {
                    case ControllerLinkState.Connecting when previous != ControllerLinkState.Connecting:
                        yield return new(e.At, ActivityKind.Info, "Connecting to controller", Address(link.Target));
                        break;
                    // Stopping (sleep, closing the app) also ends in NoController, but the controller is still chosen.
                    case ControllerLinkState.NoController when link.Target is null && previous is not null and not ControllerLinkState.NoController:
                        yield return new(e.At, ActivityKind.Info, "No controller chosen", "");
                        break;
                }

                break;

            case ControllerConnectedEvent connected:
                yield return new(e.At, ActivityKind.Info, "Controller connected", ControllerUnit);
                yield return new(e.At, ActivityKind.Debug, "Controller details", ControllerDetails(connected));
                if (connected.Outcome == ConnectOutcome.HandshakeFailed)
                {
                    var received = connected.ReceivedBytes.Length == 0 ? "nothing" : RawDumpFormat.ToHex(connected.ReceivedBytes);
                    yield return new(e.At, ActivityKind.Warning, ControllerSession.HandshakeFailedMessage, $"Received: {received}");
                }

                break;

            case ControllerDroppedEvent dropped:
                yield return new(e.At, ActivityKind.Info, "Controller link dropped", dropped.SinceLastButton is { } idle
                    ? string.Create(CultureInfo.InvariantCulture, $"Asleep after {idle.TotalSeconds:0} s without a press")
                    : "No button pressed since connecting");
                break;

            case ControllerWokeEvent:
                yield return new(e.At, ActivityKind.Info, "Controller found", "Woken by a button press");
                break;

            case ConnectFailedEvent failed:
                yield return new(e.At, ActivityKind.Error, "Could not connect", string.Create(CultureInfo.InvariantCulture, $"Trying again in {failed.Delay.TotalSeconds:0} s"));
                break;

            case AdapterEvent adapter:
                bool wasConnected;
                lock (_gate)
                {
                    wasConnected = _linkState is ControllerLinkState.Ready or ControllerLinkState.HandshakeFailed;
                }

                if (adapter.State != BluetoothAdapterState.On && wasConnected)
                {
                    yield return new(e.At, ActivityKind.Info, "Controller link dropped", "Bluetooth turned off");
                }

                yield return adapter.State switch
                {
                    BluetoothAdapterState.Missing => new(e.At, ActivityKind.Error, "No Bluetooth adapter found", ""),
                    BluetoothAdapterState.Off => new(e.At, ActivityKind.Error, "Bluetooth is off", ""),
                    _ => new(e.At, ActivityKind.Info, "Bluetooth is on", ""),
                };
                break;

            case LinkIntervalEvent interval:
                yield return new(e.At, ActivityKind.Debug, "Link interval changed", string.Create(CultureInfo.InvariantCulture, $"{interval.Interval.TotalMilliseconds:0.##} ms"));
                break;

            case BatteryEvent battery:
                yield return new(e.At, ActivityKind.Debug, "Battery", string.Create(CultureInfo.InvariantCulture, $"{battery.Percent} %"));
                break;

            case ButtonChangedEvent button:
                var kind = button.Button.Event.Kind == ButtonEventKind.Press ? "pressed" : "released";
                if (ButtonForwarder.ButtonFor(button.Button.Action) is { } obcButton)
                {
                    lock (_gate)
                    {
                        var key = (obcButton, button.Button.Event.Kind == ButtonEventKind.Press);
                        if (!_pendingButtons.TryGetValue(key, out var queue))
                        {
                            _pendingButtons[key] = queue = new Queue<string>();
                        }

                        queue.Enqueue($"{button.Button.Event.Button} {kind} → {ActionName(button.Button.Action)}");
                    }
                }
                else
                {
                    yield return new(e.At, ActivityKind.Info, $"{button.Button.Event.Button} {kind}", "No action", ActivityEntry.NoLatency);
                }

                break;

            case ButtonSentEvent sent:
                yield return new(e.At, ActivityKind.Sent, ButtonRow(sent.Sent.Button, sent.Sent.Pressed), "Sent", FormatLatency(sent.Sent.Latency));
                break;

            case ButtonDroppedEvent dropped:
                yield return new(e.At, ActivityKind.Dropped, ButtonRow(dropped.Dropped.Button, dropped.Dropped.Pressed), DropReason(dropped.Dropped.Reason), ActivityEntry.NoLatency);
                break;

            case ServerStartedEvent started:
                if (started.Listen.PreferredPortInUse)
                {
                    yield return new(e.At, ActivityKind.Warning, $"Port {started.Listen.PreferredPort} is in use", $"Using port {started.Listen.Port}");
                }

                yield return new(e.At, ActivityKind.Info, "Advertising started", $"OpenBikeClick on port {started.Listen.Port}");
                break;

            case ServerStoppedEvent:
                yield return new(e.At, ActivityKind.Info, "Advertising stopped", "");
                break;

            case ServerWarningEvent warning:
                if (warning.Message is ObcServer.NoShiftSupportWarning or ObcServer.NoSteeringSupportWarning)
                {
                    ObcAppInfo? info;
                    lock (_gate)
                    {
                        info = _appInfo;
                    }

                    var missing = warning.Message == ObcServer.NoShiftSupportWarning ? "shift" : "steering";
                    yield return new(e.At, ActivityKind.Warning, $"App Info without {missing} buttons", $"Buttons: {(info is null ? "unknown" : Buttons(info.Buttons))}");
                }
                else if (!PortInUse().IsMatch(warning.Message))
                {
                    // The port warning is written with the port actually used, on ServerStartedEvent.
                    yield return new(e.At, ActivityKind.Warning, warning.Message, "");
                }

                break;

            case ClientConnectedEvent client:
                yield return new(e.At, ActivityKind.Info, "Client connected", client.Client.RemoteEndPoint);
                break;

            case ClientDisconnectedEvent client:
                yield return new(e.At, ActivityKind.Info, "MyWhoosh disconnected", client.Client.Reason is { } reason ? $"{client.Client.RemoteEndPoint}: {reason}" : client.Client.RemoteEndPoint);
                break;

            case AppInfoEvent app:
                lock (_gate)
                {
                    _appInfo = app.AppInfo;
                }

                yield return new(e.At, ActivityKind.Info, "MyWhoosh connected", $"{app.AppInfo.AppId} · version {app.AppInfo.AppVersion} · buttons {Buttons(app.AppInfo.Buttons)}");
                break;

            case ObcTrafficEvent traffic:
                yield return new(e.At, ActivityKind.Debug, traffic.Traffic.Outgoing ? "OBC out" : "OBC in", RawDumpFormat.ToHex(traffic.Traffic.Data));
                break;

            case RawTrafficEvent raw when _rawDump:
                yield return new(e.At, ActivityKind.Debug, "Raw", RawDumpFormat.Format(raw.Record));
                break;

            case FirewallHintEvent { Shown: true }:
                yield return new(e.At, ActivityKind.Info, "MyWhoosh has not connected yet", "Firewall hint shown");
                break;

            case PowerEvent power:
                yield return new(e.At, ActivityKind.Info, power.Suspending ? "Windows is going to sleep" : "Windows resumed", "");
                break;
        }
    }

    private static string ControllerDetails(ControllerConnectedEvent connected)
    {
        var battery = connected.BatteryPercent is { } b ? string.Create(CultureInfo.InvariantCulture, $"{b} %") : "unknown";
        var fastLink = connected.FastLink switch { true => "granted", false => "refused", null => "unknown" };
        return $"{BluetoothAddress.Format(connected.Address)} · battery {battery} · firmware {connected.Firmware ?? "unknown"} · fast link {fastLink}";
    }

    /// <summary>The event text of a shift row: the controller button when known, otherwise the OBC button.</summary>
    private string ButtonRow(byte button, bool pressed)
    {
        lock (_gate)
        {
            if (_pendingButtons.TryGetValue((button, pressed), out var queue) && queue.TryDequeue(out var name))
            {
                return name;
            }
        }

        return ObcButtonName(button, pressed);
    }

    private void Write(ActivityEntry entry)
    {
        var level = entry.Kind switch
        {
            ActivityKind.Debug => LogLevel.Debug,
            ActivityKind.Dropped or ActivityKind.Warning => LogLevel.Warning,
            ActivityKind.Error => LogLevel.Error,
            _ => LogLevel.Information,
        };

        LogEntry(logger, level, entry.Event, entry.Details, entry.Latency);
        EntryAdded?.Invoke(this, entry);
    }

    [LoggerMessage(Message = "{Event} | {Details} | {Latency}")]
    private static partial void LogEntry(ILogger logger, LogLevel level, string @event, string details, string latency);

    [System.Text.RegularExpressions.GeneratedRegex(@"^Port \d+ is in use$")]
    private static partial System.Text.RegularExpressions.Regex PortInUse();
}
