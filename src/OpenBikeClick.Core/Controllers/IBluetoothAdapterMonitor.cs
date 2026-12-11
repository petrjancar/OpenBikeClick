namespace OpenBikeClick.Core.Controllers;

/// <summary>The PC's Bluetooth LE adapter, as far as the app can use it.</summary>
public enum BluetoothAdapterState
{
    /// <summary>No Bluetooth LE adapter: "No Bluetooth adapter found".</summary>
    Missing,

    /// <summary>The radio is off: "Bluetooth is off".</summary>
    Off,

    On,
}

/// <summary>Reports the Bluetooth adapter's state and its changes; implemented by a thin OS adapter (winui-app design D4).</summary>
public interface IBluetoothAdapterMonitor : IDisposable
{
    /// <summary>Raised when <see cref="State"/> changes, possibly on a background thread.</summary>
    event EventHandler<BluetoothAdapterState>? StateChanged;

    /// <summary>The last state read; <see cref="BluetoothAdapterState.Missing"/> before <see cref="StartAsync"/>.</summary>
    BluetoothAdapterState State { get; }

    /// <summary>Reads the adapter and starts watching its radio.</summary>
    Task<BluetoothAdapterState> StartAsync(CancellationToken cancellationToken);
}
