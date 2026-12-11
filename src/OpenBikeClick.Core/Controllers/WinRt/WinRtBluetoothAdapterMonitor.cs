using System.Diagnostics.CodeAnalysis;
using Windows.Devices.Bluetooth;
using Windows.Devices.Radios;

namespace OpenBikeClick.Core.Controllers.WinRt;

/// <summary>
/// Windows Bluetooth adapter state: the default adapter (none means missing) and its radio, watched for
/// changes. Thin by design (winui-app design D4); decisions are in the controller supervisor.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over Windows Bluetooth APIs; checked on hardware.")]
public sealed class WinRtBluetoothAdapterMonitor : IBluetoothAdapterMonitor
{
    private readonly Lock _gate = new();
    private Radio? _radio;
    private BluetoothAdapterState _state = BluetoothAdapterState.Missing;

    public event EventHandler<BluetoothAdapterState>? StateChanged;

    public BluetoothAdapterState State
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>Reads the adapter once; later calls return the watched state.</summary>
    public async Task<BluetoothAdapterState> StartAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_radio is not null)
            {
                return _state;
            }
        }

        var adapter = await BluetoothAdapter.GetDefaultAsync().AsTask(cancellationToken).ConfigureAwait(false);
        if (adapter is null || !adapter.IsLowEnergySupported)
        {
            Update(BluetoothAdapterState.Missing);
            return BluetoothAdapterState.Missing;
        }

        var radio = await adapter.GetRadioAsync().AsTask(cancellationToken).ConfigureAwait(false);
        lock (_gate)
        {
            _radio = radio;
        }

        radio.StateChanged += OnRadioStateChanged;
        var state = ToState(radio.State);
        Update(state);
        return state;
    }

    public void Dispose()
    {
        Radio? radio;
        lock (_gate)
        {
            radio = _radio;
            _radio = null;
        }

        if (radio is not null)
        {
            radio.StateChanged -= OnRadioStateChanged;
        }
    }

    private static BluetoothAdapterState ToState(RadioState state) =>
        state == RadioState.On ? BluetoothAdapterState.On : BluetoothAdapterState.Off;

    private void OnRadioStateChanged(Radio sender, object args) => Update(ToState(sender.State));

    private void Update(BluetoothAdapterState state)
    {
        lock (_gate)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;
        }

        StateChanged?.Invoke(this, state);
    }
}
