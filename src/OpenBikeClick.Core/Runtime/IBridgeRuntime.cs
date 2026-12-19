using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Runtime;

/// <summary>What the window reads from and asks of the runtime; implemented by <see cref="BridgeRuntime"/>.</summary>
public interface IBridgeRuntime
{
    /// <summary>Everything the runtime does, possibly on background threads.</summary>
    event EventHandler<RuntimeEvent>? Event;

    /// <summary>The Bluetooth transport, shared with the device list's scanner.</summary>
    IControllerTransport Transport { get; }

    ControllerLinkState LinkState { get; }

    BluetoothAdapterState Adapter { get; }

    ulong? Target { get; }

    int? BatteryPercent { get; }

    /// <summary>How the running server listens, or <c>null</c> while it is stopped.</summary>
    ListenResult? Listen { get; }

    /// <summary>When the running server started, or <c>null</c> while it is stopped.</summary>
    DateTimeOffset? ServerStartedAt { get; }

    bool IsClientConnected { get; }

    ObcAppInfo? ClientAppInfo { get; }

    bool FirewallHintShown { get; }

    /// <summary>Connects another controller, or forgets it with <c>null</c>.</summary>
    Task SetTargetAsync(ulong? address);

    /// <summary>Connects the chosen controller while the runtime waits for the user (manual-connect design D2).</summary>
    Task ConnectAsync();

    /// <summary>"Try again" after a failed connect.</summary>
    void Retry();
}
