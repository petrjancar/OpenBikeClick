using System.Text;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Controllers;

public enum ControllerSessionState
{
    Disconnected,
    WaitingForAdvertisement,
    Connecting,
    Handshaking,

    /// <summary>Connected, handshake answered, button messages flow.</summary>
    Ready,

    /// <summary>Connected, but the handshake was not answered; messages are still decoded and dumped.</summary>
    HandshakeFailed,
}

public enum ConnectOutcome
{
    Ready,
    HandshakeFailed,
    NotFound,
    ConnectFailed,
}

public sealed record ConnectResult(ConnectOutcome Outcome, string Message, byte[] ReceivedBytes)
{
    public bool IsConnected => Outcome is ConnectOutcome.Ready or ConnectOutcome.HandshakeFailed;
}

/// <summary>A press or release with the action the fixed assignment gives it.</summary>
/// <param name="ReceivedTimestamp">The <see cref="TimeProvider.GetTimestamp"/> value when the notification arrived, for latency (AC-2).</param>
public sealed record ControllerButtonEvent(ButtonEvent Event, ButtonAction Action, long ReceivedTimestamp);

/// <summary>A decoded message from the async characteristic, with its raw bytes.</summary>
public sealed record ReceivedMessage(DateTimeOffset ReceivedAt, byte[] Data, ClickMessage Message);

public sealed class ControllerSessionOptions
{
    public HandshakeVariant Handshake { get; init; } = HandshakeVariant.Default;

    public TimeSpan HandshakeTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How long discovery, subscribing, reading and the handshake may take together. A Bluetooth call on a link that
    /// dropped may never return, so the setup is abandoned after this long, or at once when the link drops.
    /// </summary>
    public TimeSpan SetupTimeout { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>How long to wait for a fresh advertisement before connecting.</summary>
    public TimeSpan AdvertisementTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>When set, the reset command is written after this long without a button message (keep-awake experiment).</summary>
    public TimeSpan? ResetAfterIdle { get; init; }

    /// <summary>When set, a throughput-optimized link is requested right after connecting (design D11).</summary>
    public bool FastLink { get; init; }
}

/// <summary>
/// One controller connection at a time (FR-8): waits for a fresh advertisement, connects, discovers
/// services, subscribes, reads battery and firmware revision, performs the handshake and turns
/// messages into button events. A dropped link is reported; <see cref="ControllerSupervisor"/> reconnects.
/// </summary>
/// <remarks>Events may be raised on background threads.</remarks>
public sealed class ControllerSession(IControllerTransport transport, TimeProvider timeProvider, ControllerSessionOptions? options = null)
    : IAsyncDisposable
{
    public const string NotFoundMessage = "Controller not found; press a button on it to wake it";
    public const string ConnectFailedMessage = "Could not connect; make sure the controller is not paired in another app";
    public const string HandshakeFailedMessage = "Controller handshake failed";

    private static readonly Guid[] RequiredCharacteristics = [ClickUuids.Async, ClickUuids.SyncRx, ClickUuids.SyncTx];

    private readonly ControllerSessionOptions _options = options ?? new ControllerSessionOptions();
    private readonly ButtonEdgeDetector _detector = new();
    private readonly List<byte> _handshakeBytes = [];
    private readonly Lock _gate = new();

    private IControllerConnection? _connection;
    private TaskCompletionSource<bool> _handshakeReply = NewCompletionSource();
    private TaskCompletionSource<bool> _closed = NewCompletionSource();
    private ITimer? _idleTimer;
    private ControllerSessionState _state;
    private int? _batteryPercent;
    private DateTimeOffset? _lastButtonMessageAt;

    public event EventHandler<ControllerSessionState>? StateChanged;

    public event EventHandler<ControllerButtonEvent>? ButtonChanged;

    public event EventHandler<ReceivedMessage>? MessageReceived;

    public event EventHandler<int>? BatteryChanged;

    /// <summary>Raised with the detection time when the link drops; not raised by <see cref="DisconnectAsync"/>.</summary>
    public event EventHandler<DateTimeOffset>? Disconnected;

    /// <summary>Raised when the idle reset command has been written.</summary>
    public event EventHandler<DateTimeOffset>? IdleResetSent;

    /// <summary>Raised with the new connection interval when the link's parameters change.</summary>
    public event EventHandler<TimeSpan>? ConnectionIntervalChanged;

    public event EventHandler<RawTrafficRecord>? RawTraffic;

    public ControllerSessionState State
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>Battery level in percent, or <c>null</c> when unknown (FR-12).</summary>
    public int? BatteryPercent
    {
        get
        {
            lock (_gate)
            {
                return _batteryPercent;
            }
        }
    }

    public string? FirmwareRevision { get; private set; }

    /// <summary>Whether the fast link was granted, or <c>null</c> when it was not requested.</summary>
    public bool? FastLinkGranted { get; private set; }

    /// <summary>The current connection interval, or <c>null</c> when unknown or disconnected.</summary>
    public TimeSpan? ConnectionInterval
    {
        get
        {
            IControllerConnection? connection;
            lock (_gate)
            {
                connection = _connection;
            }

            return connection?.ConnectionInterval;
        }
    }

    /// <summary>The services found by the last discovery, also when connecting failed afterwards.</summary>
    public IReadOnlyList<GattServiceInfo> Services { get; private set; } = [];

    public DateTimeOffset? LastButtonMessageAt
    {
        get
        {
            lock (_gate)
            {
                return _lastButtonMessageAt;
            }
        }
    }

    public async Task<ConnectResult> ConnectAsync(ulong address, CancellationToken cancellationToken = default)
    {
        await DisconnectAsync().ConfigureAwait(false);

        lock (_gate)
        {
            _batteryPercent = null;
            _lastButtonMessageAt = null;
        }

        FirmwareRevision = null;
        FastLinkGranted = null;
        Services = [];

        SetState(ControllerSessionState.WaitingForAdvertisement);
        if (!await WaitForAdvertisementAsync(address, cancellationToken).ConfigureAwait(false))
        {
            SetState(ControllerSessionState.Disconnected);
            return new ConnectResult(ConnectOutcome.NotFound, NotFoundMessage, []);
        }

        SetState(ControllerSessionState.Connecting);
        IControllerConnection connection;
        try
        {
            connection = await transport.ConnectAsync(address, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            SetState(ControllerSessionState.Disconnected);
            return ConnectFailed();
        }

        lock (_gate)
        {
            _connection = connection;
            _detector.Reset();
            _handshakeBytes.Clear();
            _handshakeReply = NewCompletionSource();
            _closed = NewCompletionSource();
        }

        connection.ValueChanged += OnValueChanged;
        connection.Disconnected += OnConnectionDisconnected;
        connection.ConnectionIntervalChanged += OnConnectionIntervalChanged;

        if (_options.FastLink)
        {
            FastLinkGranted = TryRequestFastLink(connection);
        }

        return await SetUpBoundedAsync(connection, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Closes the current connection, if any, without reporting a link drop.</summary>
    public async Task DisconnectAsync()
    {
        IControllerConnection? connection;
        lock (_gate)
        {
            connection = _connection;
        }

        if (connection is not null)
        {
            await CloseAsync(connection, linkDropped: false).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync() => await DisconnectAsync().ConfigureAwait(false);

    private static TaskCompletionSource<bool> NewCompletionSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static bool HasRequiredCharacteristics(IReadOnlyList<GattServiceInfo> services) =>
        RequiredCharacteristics.All(uuid => services.Any(service => service.Characteristics.Any(c => c.Uuid == uuid)));

    private static bool HasCharacteristic(IReadOnlyList<GattServiceInfo> services, Guid uuid) =>
        services.Any(service => service.Characteristics.Any(c => c.Uuid == uuid));

    private static bool TryRequestFastLink(IControllerConnection connection)
    {
        try
        {
            return connection.RequestFastLink();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return false;
        }
    }

    private static ConnectResult ConnectFailed() => new(ConnectOutcome.ConnectFailed, ConnectFailedMessage, []);

    /// <summary>
    /// Runs the setup, but stops waiting for it when the link drops, the setup timeout passes or the caller cancels:
    /// a WinRT call on a closed link may never return (found after Windows resumed, task 9.3).
    /// </summary>
    private async Task<ConnectResult> SetUpBoundedAsync(IControllerConnection connection, CancellationToken cancellationToken)
    {
        Task<bool> closed;
        lock (_gate)
        {
            closed = _closed.Task;
        }

        var abandon = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var limitCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var setup = SetUpAsync(connection, abandon.Token);
        var limit = Task.Delay(_options.SetupTimeout, timeProvider, limitCancel.Token);
        var first = await Task.WhenAny(setup, closed, limit).ConfigureAwait(false);
        await limitCancel.CancelAsync().ConfigureAwait(false);

        if (first == setup)
        {
            abandon.Dispose();
            try
            {
                return await setup.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                await CloseAsync(connection, linkDropped: false).ConfigureAwait(false);
                throw;
            }
        }

        // Leave the hanging call behind; it ends on its own, if ever, and changes nothing then.
        await abandon.CancelAsync().ConfigureAwait(false);
        _ = setup.ContinueWith(
            task =>
            {
                _ = task.Exception;
                abandon.Dispose();
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        await CloseAsync(connection, linkDropped: false).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return ConnectFailed();
    }

    private async Task<ConnectResult> SetUpAsync(IControllerConnection connection, CancellationToken cancellationToken)
    {
        try
        {
            if (!await DiscoverAsync(connection, cancellationToken).ConfigureAwait(false))
            {
                await CloseAsync(connection, linkDropped: false).ConfigureAwait(false);
                return ConnectFailed();
            }

            await connection.SubscribeAsync(ClickUuids.Async, cancellationToken).ConfigureAwait(false);
            await connection.SubscribeAsync(ClickUuids.SyncTx, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await CloseAsync(connection, linkDropped: false).ConfigureAwait(false);
            return ConnectFailed();
        }

        await ReadDeviceInformationAsync(connection, cancellationToken).ConfigureAwait(false);

        // An abandoned setup stops here rather than change the state of the next connect.
        cancellationToken.ThrowIfCancellationRequested();
        SetState(ControllerSessionState.Handshaking);
        var answered = await HandshakeAsync(connection, cancellationToken).ConfigureAwait(false);

        byte[] received;
        lock (_gate)
        {
            received = [.. _handshakeBytes];
            if (_connection != connection)
            {
                // The link dropped during the handshake.
                return ConnectFailed();
            }
        }

        StartIdleTimer();

        if (answered)
        {
            SetState(ControllerSessionState.Ready);
            return new ConnectResult(ConnectOutcome.Ready, "Connected", received);
        }

        SetState(ControllerSessionState.HandshakeFailed);
        return new ConnectResult(ConnectOutcome.HandshakeFailed, HandshakeFailedMessage, received);
    }

    private async Task<bool> WaitForAdvertisementAsync(ulong address, CancellationToken cancellationToken)
    {
        var seen = NewCompletionSource();

        void OnAdvertisement(object? sender, RawAdvertisement advertisement)
        {
            if (advertisement.Address != address)
            {
                return;
            }

            var now = timeProvider.GetUtcNow();
            foreach (var section in advertisement.ManufacturerData)
            {
                RawTraffic?.Invoke(this, ControllerScanner.AdvertisementRecord(now, address, section));
            }

            seen.TrySetResult(true);
        }

        transport.AdvertisementReceived += OnAdvertisement;
        transport.StartScanning();
        try
        {
            return await seen.Task.WaitAsync(_options.AdvertisementTimeout, timeProvider, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return false;
        }
        finally
        {
            transport.StopScanning();
            transport.AdvertisementReceived -= OnAdvertisement;
        }
    }

    /// <summary>Discovers services, retrying once when the Zwift characteristics are missing (design D8).</summary>
    private async Task<bool> DiscoverAsync(IControllerConnection connection, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            Services = await connection.DiscoverServicesAsync(cancellationToken).ConfigureAwait(false);
            if (HasRequiredCharacteristics(Services))
            {
                return true;
            }
        }

        return false;
    }

    private async Task ReadDeviceInformationAsync(IControllerConnection connection, CancellationToken cancellationToken)
    {
        if (await TryReadAsync(connection, ClickUuids.BatteryLevel, cancellationToken).ConfigureAwait(false) is [var percent] && percent <= 100)
        {
            lock (_gate)
            {
                _batteryPercent = percent;
            }
        }

        if (await TryReadAsync(connection, ClickUuids.FirmwareRevision, cancellationToken).ConfigureAwait(false) is { Length: > 0 } revision)
        {
            FirmwareRevision = Encoding.UTF8.GetString(revision).TrimEnd('\0');
        }
    }

    private async Task<byte[]?> TryReadAsync(IControllerConnection connection, Guid characteristic, CancellationToken cancellationToken)
    {
        if (!HasCharacteristic(Services, characteristic))
        {
            return null;
        }

        try
        {
            var data = await connection.ReadAsync(characteristic, cancellationToken).ConfigureAwait(false);
            Raw(RawDirection.Read, characteristic.ToString(), data);
            return data;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<bool> HandshakeAsync(IControllerConnection connection, CancellationToken cancellationToken)
    {
        Task<bool> reply;
        lock (_gate)
        {
            reply = _handshakeReply.Task;
        }

        var commands = ClickCommands.Handshake(_options.Handshake);
        for (var index = 0; index < commands.Count; index++)
        {
            if (index > 0)
            {
                await Task.Delay(ClickCommands.HandshakeStepInterval, timeProvider, cancellationToken).ConfigureAwait(false);
            }

            if (!await WriteAsync(connection, commands[index], cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
        }

        try
        {
            return await reply.WaitAsync(_options.HandshakeTimeout, timeProvider, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>The only way the session writes: a documented command to sync RX. A failed write means the link is gone.</summary>
    private async Task<bool> WriteAsync(IControllerConnection connection, ClickCommand command, CancellationToken cancellationToken)
    {
        Raw(RawDirection.Write, ClickUuids.SyncRx.ToString(), command.Bytes.ToArray());
        try
        {
            await connection.WriteAsync(ClickUuids.SyncRx, command.Bytes, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await CloseAsync(connection, linkDropped: true).ConfigureAwait(false);
            return false;
        }
    }

    private void OnValueChanged(object? sender, CharacteristicValue value)
    {
        var now = timeProvider.GetUtcNow();
        var timestamp = timeProvider.GetTimestamp();
        Raw(value.IsIndication ? RawDirection.Indication : RawDirection.Notification, value.Characteristic.ToString(), value.Data);

        lock (_gate)
        {
            if (sender != _connection)
            {
                return;
            }

            if (_state == ControllerSessionState.Handshaking)
            {
                _handshakeBytes.AddRange(value.Data);
            }

            if (value.Characteristic == ClickUuids.SyncTx && ClickCommands.IsHandshakeReply(value.Data))
            {
                _handshakeReply.TrySetResult(true);
            }
        }

        if (value.Characteristic == ClickUuids.Async)
        {
            HandleMessage(value.Data, now, timestamp);
        }
    }

    private void HandleMessage(byte[] data, DateTimeOffset receivedAt, long receivedTimestamp)
    {
        var message = ClickMessageDecoder.Decode(data);
        MessageReceived?.Invoke(this, new ReceivedMessage(receivedAt, data, message));

        switch (message)
        {
            case ButtonStateMessage buttons:
                IReadOnlyList<ButtonEvent> events;
                lock (_gate)
                {
                    _lastButtonMessageAt = receivedAt;
                    events = _detector.Process(buttons.Pressed, receivedAt);
                    RestartIdleTimer();
                }

                foreach (var buttonEvent in events)
                {
                    ButtonChanged?.Invoke(this, new ControllerButtonEvent(buttonEvent, ButtonAssignment.ActionFor(buttonEvent.Button), receivedTimestamp));
                }

                break;

            case BatteryMessage battery:
                lock (_gate)
                {
                    _batteryPercent = battery.Percent;
                }

                BatteryChanged?.Invoke(this, battery.Percent);
                break;
        }
    }

    private void OnConnectionIntervalChanged(object? sender, TimeSpan interval)
    {
        lock (_gate)
        {
            if (sender != _connection)
            {
                return;
            }
        }

        ConnectionIntervalChanged?.Invoke(this, interval);
    }

    private void OnConnectionDisconnected(object? sender, EventArgs e)
    {
        if (sender is IControllerConnection connection)
        {
            _ = CloseAsync(connection, linkDropped: true);
        }
    }

    private void StartIdleTimer()
    {
        if (_options.ResetAfterIdle is not { } idle)
        {
            return;
        }

        lock (_gate)
        {
            _idleTimer?.Dispose();
            _idleTimer = timeProvider.CreateTimer(_ => _ = SendIdleResetAsync(), null, idle, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Restarts the idle countdown; the caller holds the lock.</summary>
    private void RestartIdleTimer()
    {
        if (_options.ResetAfterIdle is { } idle)
        {
            _idleTimer?.Change(idle, Timeout.InfiniteTimeSpan);
        }
    }

    private async Task SendIdleResetAsync()
    {
        IControllerConnection? connection;
        lock (_gate)
        {
            connection = _connection;
        }

        if (connection is not null && await WriteAsync(connection, ClickCommands.Reset, CancellationToken.None).ConfigureAwait(false))
        {
            IdleResetSent?.Invoke(this, timeProvider.GetUtcNow());
        }
    }

    private async Task CloseAsync(IControllerConnection connection, bool linkDropped)
    {
        lock (_gate)
        {
            if (_connection != connection)
            {
                return;
            }

            _connection = null;
            _idleTimer?.Dispose();
            _idleTimer = null;
            _handshakeReply.TrySetResult(false);
            _closed.TrySetResult(true);
        }

        connection.ValueChanged -= OnValueChanged;
        connection.Disconnected -= OnConnectionDisconnected;
        connection.ConnectionIntervalChanged -= OnConnectionIntervalChanged;
        SetState(ControllerSessionState.Disconnected);

        if (linkDropped)
        {
            var now = timeProvider.GetUtcNow();
            Raw(RawDirection.Disconnect, string.Empty, []);
            Disconnected?.Invoke(this, now);
        }

        try
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The link is already gone; there is nothing more to release.
        }
    }

    private void SetState(ControllerSessionState state)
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

    private void Raw(RawDirection direction, string source, byte[] data) =>
        RawTraffic?.Invoke(this, new RawTrafficRecord(timeProvider.GetUtcNow(), direction, source, data));
}
