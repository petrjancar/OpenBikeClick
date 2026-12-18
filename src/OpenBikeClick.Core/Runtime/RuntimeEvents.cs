using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Runtime;

/// <summary>Something the runtime did or saw, for the window and the log (winui-app design D5, D7).</summary>
public abstract record RuntimeEvent(DateTimeOffset At);

/// <summary>The controller link changed state; <paramref name="Target"/> is the chosen controller.</summary>
public sealed record LinkStateEvent(DateTimeOffset At, ControllerLinkState State, ulong? Target) : RuntimeEvent(At);

/// <summary>The Bluetooth adapter changed state.</summary>
public sealed record AdapterEvent(DateTimeOffset At, BluetoothAdapterState State) : RuntimeEvent(At);

/// <summary>The controller connected and answered the handshake (<see cref="ConnectOutcome.Ready"/>) or not, with the bytes received.</summary>
public sealed record ControllerConnectedEvent(DateTimeOffset At, ulong Address, ConnectOutcome Outcome, byte[] ReceivedBytes, int? BatteryPercent, string? Firmware, bool? FastLink) : RuntimeEvent(At);

/// <summary>The controller dropped the link; <paramref name="SinceLastButton"/> is <c>null</c> when no button message came.</summary>
public sealed record ControllerDroppedEvent(DateTimeOffset At, TimeSpan? SinceLastButton) : RuntimeEvent(At);

/// <summary>A sleeping controller advertised again; the press that woke it is lost.</summary>
public sealed record ControllerWokeEvent(DateTimeOffset At) : RuntimeEvent(At);

/// <summary>A connect failed; the next attempt is after <paramref name="Delay"/>.</summary>
public sealed record ConnectFailedEvent(DateTimeOffset At, TimeSpan Delay) : RuntimeEvent(At);

public sealed record BatteryEvent(DateTimeOffset At, int Percent) : RuntimeEvent(At);

/// <summary>Windows changed the controller link's connection interval during a session.</summary>
public sealed record LinkIntervalEvent(DateTimeOffset At, TimeSpan Interval) : RuntimeEvent(At);

/// <summary>A controller button was pressed or released.</summary>
public sealed record ButtonChangedEvent(DateTimeOffset At, ControllerButtonEvent Button) : RuntimeEvent(At);

/// <summary>A raw BLE record, for the raw dump.</summary>
public sealed record RawTrafficEvent(DateTimeOffset At, RawTrafficRecord Record) : RuntimeEvent(At);

/// <summary>The OBC server listens on <see cref="ListenResult.Port"/> and is advertised.</summary>
public sealed record ServerStartedEvent(DateTimeOffset At, ListenResult Listen) : RuntimeEvent(At);

public sealed record ServerStoppedEvent(DateTimeOffset At) : RuntimeEvent(At);

/// <summary>A server warning, such as the preferred port in use or no shift support.</summary>
public sealed record ServerWarningEvent(DateTimeOffset At, string Message) : RuntimeEvent(At);

public sealed record ClientConnectedEvent(DateTimeOffset At, ObcClientChange Client) : RuntimeEvent(At);

public sealed record ClientDisconnectedEvent(DateTimeOffset At, ObcClientChange Client) : RuntimeEvent(At);

public sealed record AppInfoEvent(DateTimeOffset At, ObcAppInfo AppInfo) : RuntimeEvent(At);

/// <summary>A button message was sent to the client, with its latency (FR-19).</summary>
public sealed record ButtonSentEvent(DateTimeOffset At, ObcButtonSent Sent) : RuntimeEvent(At);

/// <summary>A button message was not sent (FR-4).</summary>
public sealed record ButtonDroppedEvent(DateTimeOffset At, ObcButtonDropped Dropped) : RuntimeEvent(At);

/// <summary>OBC bytes in or out, for the debug log.</summary>
public sealed record ObcTrafficEvent(DateTimeOffset At, ObcTraffic Traffic) : RuntimeEvent(At);

/// <summary>The firewall hint was shown or cleared.</summary>
public sealed record FirewallHintEvent(DateTimeOffset At, bool Shown) : RuntimeEvent(At);

/// <summary>Windows is going to sleep (<paramref name="Suspending"/>) or has resumed.</summary>
public sealed record PowerEvent(DateTimeOffset At, bool Suspending) : RuntimeEvent(At);
