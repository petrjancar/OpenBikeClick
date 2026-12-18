using System.Threading.Channels;

namespace OpenBikeClick.Core.Obc;

/// <summary>Settings of the OBC server.</summary>
public sealed class ObcServerOptions
{
    /// <summary>The stable TXT id (design D7).</summary>
    public required string DeviceId { get; init; }

    public int PreferredPort { get; init; } = ObcServiceInfo.DefaultPreferredPort;

    /// <summary>How often Device Status is sent while a client is connected (FR-18, design D8).</summary>
    public TimeSpan StatusInterval { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>A write that takes longer than this means the client is gone.</summary>
    public TimeSpan WriteTimeout { get; init; } = TimeSpan.FromSeconds(5);
}

/// <summary>
/// The OpenBikeControl device role: listens, advertises, serves one client at a time and forwards button events.
/// One loop does all writes and all client bookkeeping, in the order work arrives (design D3, D4, D8).
/// </summary>
public sealed class ObcServer : IAsyncDisposable
{
    public const string NoShiftSupportWarning = "MyWhoosh did not report shift support";
    public const string NoSteeringSupportWarning = "MyWhoosh did not report steering support";

    private readonly IObcListener _listener;
    private readonly IServiceAdvertiser _advertiser;
    private readonly ObcServerOptions _options;
    private readonly TimeProvider _time;
    private readonly Channel<Work> _work = Channel.CreateUnbounded<Work>(new UnboundedChannelOptions { SingleReader = true });
    private readonly CancellationTokenSource _stopping = new();
    private Task _acceptLoop = Task.CompletedTask;
    private Task _writerLoop = Task.CompletedTask;
    private ITimer? _statusTimer;
    private Client? _client;
    private int? _battery;
    private bool _controllerConnected;
    private int _state;

    public ObcServer(IObcListener listener, IServiceAdvertiser advertiser, ObcServerOptions options, TimeProvider time)
    {
        _listener = listener;
        _advertiser = advertiser;
        _options = options;
        _time = time;
    }

    /// <summary>Raised when the server could not do something but keeps running, such as a taken port.</summary>
    public event EventHandler<string>? Warning;

    public event EventHandler<ObcClientChange>? ClientConnected;

    public event EventHandler<ObcClientChange>? ClientDisconnected;

    public event EventHandler<ObcAppInfo>? AppInfoReceived;

    public event EventHandler<ObcButtonSent>? ButtonSent;

    public event EventHandler<ObcButtonDropped>? ButtonDropped;

    public event EventHandler<ObcTraffic>? Traffic;

    /// <summary>The port the server listens on, once started.</summary>
    public int? Port { get; private set; }

    public bool IsClientConnected => Volatile.Read(ref _client) is not null;

    /// <summary>The connected client's App Info, or <c>null</c> when there is no client or it sent none.</summary>
    public ObcAppInfo? ClientAppInfo => Volatile.Read(ref _client)?.AppInfo;

    public async Task<ListenResult> StartAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref _state, 1, 0) != 0)
        {
            throw new InvalidOperationException("The server can be started once.");
        }

        var result = _listener.Start(_options.PreferredPort);
        Port = result.Port;
        if (result.PreferredPortInUse)
        {
            Warning?.Invoke(this, $"Port {result.PreferredPort} is in use");
        }

        try
        {
            await _advertiser.RegisterAsync(ObcServiceInfo.Advertisement(result.Port, _options.DeviceId), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Warning?.Invoke(this, $"mDNS advertisement failed: {exception.Message}");
        }

        _writerLoop = Task.Run(WriterLoopAsync, CancellationToken.None);
        _acceptLoop = Task.Run(AcceptLoopAsync, CancellationToken.None);
        _statusTimer = _time.CreateTimer(_ => Post(new StatusTick()), null, _options.StatusInterval, _options.StatusInterval);
        return result;
    }

    /// <summary>Queues a button press or release for the client (non-blocking, safe from any thread).</summary>
    /// <param name="receivedTimestamp">The <see cref="TimeProvider.GetTimestamp"/> value at controller notification receipt.</param>
    public void SendButton(byte button, bool pressed, long receivedTimestamp)
    {
        if (!Post(new ButtonWork(button, pressed, receivedTimestamp)))
        {
            ButtonDropped?.Invoke(this, new ObcButtonDropped(button, pressed, "server is not running"));
        }
    }

    /// <summary>Updates the controller's battery (<c>null</c> when unknown) and readiness for Device Status.</summary>
    public void SetControllerStatus(int? batteryPercent, bool connected) => Post(new StatusWork(batteryPercent, connected));

    public async Task StopAsync()
    {
        if (Interlocked.Exchange(ref _state, 2) != 1)
        {
            return;
        }

        try
        {
            await _advertiser.UnregisterAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Warning?.Invoke(this, $"mDNS withdrawal failed: {exception.Message}");
        }

        _statusTimer?.Dispose();
        await _stopping.CancelAsync().ConfigureAwait(false);
        _work.Writer.TryComplete();
        await _listener.DisposeAsync().ConfigureAwait(false);
        await Task.WhenAll(_acceptLoop, _writerLoop).ConfigureAwait(false);
        if (_client is { } client)
        {
            await DropClientAsync(client, "server stopped").ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _stopping.Dispose();
    }

    private bool Post(Work work) => Volatile.Read(ref _state) == 1 && _work.Writer.TryWrite(work);

    private async Task AcceptLoopAsync()
    {
        var token = _stopping.Token;
        while (!token.IsCancellationRequested)
        {
            try
            {
                var connection = await _listener.AcceptAsync(token).ConfigureAwait(false);
                if (!Post(new ClientAttached(connection)))
                {
                    await connection.DisposeAsync().ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (Exception exception)
            {
                Warning?.Invoke(this, $"Accepting a client failed: {exception.Message}");
            }
        }
    }

    private async Task ReadLoopAsync(IObcConnection connection)
    {
        var buffer = new byte[1024];
        var token = _stopping.Token;
        try
        {
            while (true)
            {
                var read = await connection.ReadAsync(buffer, token).ConfigureAwait(false);
                if (read == 0)
                {
                    Post(new ClientGone(connection, "closed by the client"));
                    return;
                }

                Post(new Incoming(connection, buffer[..read]));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Post(new ClientGone(connection, $"read failed: {exception.Message}"));
        }
    }

    private async Task WriterLoopAsync()
    {
        await foreach (var work in _work.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            switch (work)
            {
                case ClientAttached attached:
                    await AttachAsync(attached.Connection).ConfigureAwait(false);
                    break;
                case ClientGone gone when _client?.Connection == gone.Connection:
                    await DropClientAsync(_client, gone.Reason).ConfigureAwait(false);
                    break;
                case Incoming incoming when _client?.Connection == incoming.Connection:
                    HandleIncoming(_client, incoming.Data);
                    break;
                case ButtonWork button:
                    await HandleButtonAsync(button).ConfigureAwait(false);
                    break;
                case StatusWork status:
                    await HandleStatusAsync(status).ConfigureAwait(false);
                    break;
                case StatusTick when _client is { } client:
                    await WriteAsync(client, ObcMessages.DeviceStatus(_battery, _controllerConnected)).ConfigureAwait(false);
                    break;
            }
        }
    }

    private async Task AttachAsync(IObcConnection connection)
    {
        if (_client is { } previous)
        {
            await DropClientAsync(previous, "replaced by a new client").ConfigureAwait(false);
        }

        var client = new Client(connection);
        Volatile.Write(ref _client, client);
        ClientConnected?.Invoke(this, new ObcClientChange(connection.RemoteEndPoint, null));
        _ = Task.Run(() => ReadLoopAsync(connection), CancellationToken.None);
        await WriteAsync(client, ObcMessages.DeviceStatus(_battery, _controllerConnected)).ConfigureAwait(false);
    }

    private async Task DropClientAsync(Client client, string reason)
    {
        if (_client == client)
        {
            Volatile.Write(ref _client, null);
        }

        try
        {
            await client.Connection.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Warning?.Invoke(this, $"Closing the client failed: {exception.Message}");
        }

        ClientDisconnected?.Invoke(this, new ObcClientChange(client.Connection.RemoteEndPoint, reason));
    }

    private void HandleIncoming(Client client, byte[] data)
    {
        Traffic?.Invoke(this, new ObcTraffic(_time.GetUtcNow(), Outgoing: false, data));
        foreach (var message in client.Reader.Read(data))
        {
            switch (message)
            {
                case ObcAppInfo info:
                    client.AppInfo = info;
                    AppInfoReceived?.Invoke(this, info);
                    if (!info.SupportsShifting)
                    {
                        Warning?.Invoke(this, NoShiftSupportWarning);
                    }

                    if (!info.SupportsSteering)
                    {
                        Warning?.Invoke(this, NoSteeringSupportWarning);
                    }

                    break;
                case ObcUnreadable unreadable:
                    Warning?.Invoke(this, $"Unreadable client message ({unreadable.Reason}): {Convert.ToHexString(unreadable.Data)}");
                    break;
                case ObcHaptic:
                    // Haptic feedback is out of scope (docs/poc-spec.md) and ignored.
                    break;
                case ObcKeepAlive:
                    // Only keeps the connection alive; it is logged with the rest of the traffic.
                    break;
            }
        }
    }

    private async Task HandleButtonAsync(ButtonWork button)
    {
        if (_client is not { } client)
        {
            ButtonDropped?.Invoke(this, new ObcButtonDropped(button.Button, button.Pressed, "no client connected"));
            return;
        }

        if (!button.Pressed && !client.Pressed.Contains(button.Button))
        {
            ButtonDropped?.Invoke(this, new ObcButtonDropped(button.Button, button.Pressed, "the client did not receive the press"));
            return;
        }

        if (!await WriteAsync(client, ObcMessages.ButtonState(button.Button, button.Pressed)).ConfigureAwait(false))
        {
            ButtonDropped?.Invoke(this, new ObcButtonDropped(button.Button, button.Pressed, "write to the client failed"));
            return;
        }

        if (button.Pressed)
        {
            client.Pressed.Add(button.Button);
        }
        else
        {
            client.Pressed.Remove(button.Button);
        }

        ButtonSent?.Invoke(this, new ObcButtonSent(button.Button, button.Pressed, _time.GetElapsedTime(button.ReceivedTimestamp)));
    }

    private async Task HandleStatusAsync(StatusWork status)
    {
        if (status.Battery == _battery && status.Connected == _controllerConnected)
        {
            return;
        }

        _battery = status.Battery;
        _controllerConnected = status.Connected;
        if (_client is { } client)
        {
            await WriteAsync(client, ObcMessages.DeviceStatus(_battery, _controllerConnected)).ConfigureAwait(false);
        }
    }

    private async Task<bool> WriteAsync(Client client, byte[] message)
    {
        try
        {
            using var timeout = new CancellationTokenSource(_options.WriteTimeout, _time);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, _stopping.Token);
            await client.Connection.WriteAsync(message, linked.Token).ConfigureAwait(false);
            Traffic?.Invoke(this, new ObcTraffic(_time.GetUtcNow(), Outgoing: true, message));
            return true;
        }
        catch (Exception exception)
        {
            var reason = exception is OperationCanceledException ? "write timed out" : $"write failed: {exception.Message}";
            await DropClientAsync(client, reason).ConfigureAwait(false);
            return false;
        }
    }

    private sealed class Client(IObcConnection connection)
    {
        public IObcConnection Connection { get; } = connection;

        public ObcStreamReader Reader { get; } = new(ObcDirection.ClientToServer);

        public HashSet<byte> Pressed { get; } = [];

        public ObcAppInfo? AppInfo { get; set; }
    }

    private abstract record Work;

    private sealed record ClientAttached(IObcConnection Connection) : Work;

    private sealed record ClientGone(IObcConnection Connection, string Reason) : Work;

    private sealed record Incoming(IObcConnection Connection, byte[] Data) : Work;

    private sealed record ButtonWork(byte Button, bool Pressed, long ReceivedTimestamp) : Work;

    private sealed record StatusWork(int? Battery, bool Connected) : Work;

    private sealed record StatusTick : Work;
}
