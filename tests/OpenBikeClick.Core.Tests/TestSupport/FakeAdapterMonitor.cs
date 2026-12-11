using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>An adapter monitor whose state the test sets.</summary>
internal sealed class FakeAdapterMonitor(BluetoothAdapterState initial = BluetoothAdapterState.On) : IBluetoothAdapterMonitor
{
    private BluetoothAdapterState _initial = initial;

    public event EventHandler<BluetoothAdapterState>? StateChanged;

    public BluetoothAdapterState State { get; private set; } = BluetoothAdapterState.Missing;

    public bool Started { get; private set; }

    public bool Disposed { get; private set; }

    public Task<BluetoothAdapterState> StartAsync(CancellationToken cancellationToken)
    {
        if (!Started)
        {
            Started = true;
            State = _initial;
        }

        return Task.FromResult(State);
    }

    /// <summary>Changes the state as the OS would, raising the event when it differs.</summary>
    public void Set(BluetoothAdapterState state)
    {
        if (!Started)
        {
            _initial = state;
            return;
        }

        if (State == state)
        {
            return;
        }

        State = state;
        StateChanged?.Invoke(this, state);
    }

    public void Dispose() => Disposed = true;
}
