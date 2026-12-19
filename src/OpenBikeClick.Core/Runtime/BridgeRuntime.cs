using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Runtime;

public sealed class BridgeRuntimeOptions
{
    /// <summary>How long the server advertises without a client before the firewall hint shows.</summary>
    public TimeSpan FirewallHintDelay { get; init; } = TimeSpan.FromMinutes(2);
}

/// <summary>
/// The one object the app starts and stops (winui-app design D5): the controller supervisor, the OBC server
/// with its <see cref="ButtonForwarder"/>, the firewall hint and sleep and resume. The server runs whether
/// or not the controller is connected, so MyWhoosh may connect in any order.
/// </summary>
public sealed class BridgeRuntime : IBridgeRuntime, IAsyncDisposable
{
    private readonly IBluetoothAdapterMonitor _adapter;
    private readonly IPowerEvents _power;
    private readonly Func<ObcServer> _serverFactory;
    private readonly TimeProvider _time;
    private readonly BridgeRuntimeOptions _options;
    private readonly ControllerSupervisor _supervisor;
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private readonly Lock _gate = new();

    private ObcServer? _server;
    private ListenResult? _listen;
    private DateTimeOffset? _serverStartedAt;
    private ButtonForwarder? _forwarder;
    private ITimer? _hintTimer;
    private bool _clientSeen;
    private bool _hintShown;
    private bool _running;
    private bool _suspended;
    private bool _disposed;

    public BridgeRuntime(
        IControllerTransport transport,
        IBluetoothAdapterMonitor adapter,
        IPowerEvents power,
        Func<ObcServer> serverFactory,
        TimeProvider time,
        BridgeRuntimeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(adapter);
        ArgumentNullException.ThrowIfNull(power);
        ArgumentNullException.ThrowIfNull(serverFactory);
        ArgumentNullException.ThrowIfNull(time);
        _adapter = adapter;
        _power = power;
        _serverFactory = serverFactory;
        _time = time;
        _options = options ?? new BridgeRuntimeOptions();
        Transport = transport;

        _supervisor = new ControllerSupervisor(transport, adapter, time);
        _supervisor.StateChanged += OnLinkStateChanged;
        _supervisor.AdapterChanged += (_, state) => Raise(new AdapterEvent(Now, state));
        _supervisor.Woke += (_, at) => Raise(new ControllerWokeEvent(at));
        _supervisor.RetryScheduled += (_, delay) => Raise(new ConnectFailedEvent(Now, delay));
        _supervisor.Connected += OnControllerConnected;

        var session = _supervisor.Session;
        session.ButtonChanged += (_, button) => Raise(new ButtonChangedEvent(button.Event.ReceivedAt, button));
        session.BatteryChanged += (_, percent) => Raise(new BatteryEvent(Now, percent));
        session.ConnectionIntervalChanged += (_, interval) => Raise(new LinkIntervalEvent(Now, interval));
        session.RawTraffic += (_, record) => Raise(new RawTrafficEvent(record.Timestamp, record));
        session.Disconnected += OnControllerDropped;

        _power.Suspending += OnSuspending;
        _power.Resumed += OnResumed;
    }

    /// <summary>Everything the runtime does, in order, possibly on background threads.</summary>
    public event EventHandler<RuntimeEvent>? Event;

    /// <summary>The Bluetooth transport, shared with the device list's scanner.</summary>
    public IControllerTransport Transport { get; }

    public ControllerLinkState LinkState => _supervisor.State;

    public BluetoothAdapterState Adapter => _adapter.State;

    public ulong? Target => _supervisor.Target;

    public int? BatteryPercent => _supervisor.Session.BatteryPercent;

    /// <summary>The port the server listens on, or <c>null</c> while it is stopped.</summary>
    public int? ServerPort
    {
        get
        {
            lock (_gate)
            {
                return _server?.Port;
            }
        }
    }

    public ListenResult? Listen
    {
        get
        {
            lock (_gate)
            {
                return _listen;
            }
        }
    }

    public DateTimeOffset? ServerStartedAt
    {
        get
        {
            lock (_gate)
            {
                return _serverStartedAt;
            }
        }
    }

    public bool IsClientConnected
    {
        get
        {
            lock (_gate)
            {
                return _server?.IsClientConnected ?? false;
            }
        }
    }

    public ObcAppInfo? ClientAppInfo
    {
        get
        {
            lock (_gate)
            {
                return _server?.ClientAppInfo;
            }
        }
    }

    public bool FirewallHintShown
    {
        get
        {
            lock (_gate)
            {
                return _hintShown;
            }
        }
    }

    private DateTimeOffset Now => _time.GetUtcNow();

    /// <summary>Starts the OBC server and keeps <paramref name="target"/> connected.</summary>
    public Task StartAsync(ulong? target, CancellationToken cancellationToken) => StartAsync(target, waitForUser: false, cancellationToken);

    /// <summary>
    /// Starts the OBC server and keeps <paramref name="target"/> connected, or with <paramref name="waitForUser"/> waits for
    /// <see cref="ConnectAsync"/> before the first connect (manual-connect design D2).
    /// </summary>
    public async Task StartAsync(ulong? target, bool waitForUser, CancellationToken cancellationToken)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running)
            {
                throw new InvalidOperationException("The runtime is already running.");
            }

            _running = true;
            await StartServerAsync(cancellationToken).ConfigureAwait(false);
            await _supervisor.StartAsync(target, waitForUser, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Connects another controller, or forgets it with <c>null</c>.</summary>
    public Task SetTargetAsync(ulong? address) => _supervisor.SetTargetAsync(address);

    /// <summary>Connects the chosen controller while the runtime waits for the user.</summary>
    public Task ConnectAsync() => _supervisor.ConnectAsync();

    /// <summary>"Try again" after a failed connect.</summary>
    public void Retry() => _supervisor.Retry();

    /// <summary>Closes the controller link and stops the server before Windows sleeps (FR-20).</summary>
    public async Task SuspendAsync()
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_running || _suspended)
            {
                return;
            }

            _suspended = true;
            Raise(new PowerEvent(Now, Suspending: true));
            await _supervisor.StopAsync().ConfigureAwait(false);
            await StopServerAsync().ConfigureAwait(false);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Builds a new server and reconnects the controller after Windows resumes; a repeated resume is ignored.</summary>
    public async Task ResumeAsync()
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_running || !_suspended)
            {
                return;
            }

            _suspended = false;
            Raise(new PowerEvent(Now, Suspending: false));
            await StartServerAsync(CancellationToken.None).ConfigureAwait(false);
            // Before the first manual connect the wait goes on; after it the controller reconnects as usual.
            await _supervisor.StartAsync(_supervisor.Target, _supervisor.IsWaitingForUser, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Closes the controller link and stops the server.</summary>
    public async Task StopAsync()
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            _suspended = false;
            await _supervisor.StopAsync().ConfigureAwait(false);
            await StopServerAsync().ConfigureAwait(false);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _power.Suspending -= OnSuspending;
        _power.Resumed -= OnResumed;
        await StopAsync().ConfigureAwait(false);
        _disposed = true;
        await _supervisor.DisposeAsync().ConfigureAwait(false);
        _adapter.Dispose();
    }

    private async Task StartServerAsync(CancellationToken cancellationToken)
    {
        var server = _serverFactory();
        server.Warning += OnServerWarning;
        server.ClientConnected += OnClientConnected;
        server.ClientDisconnected += OnClientDisconnected;
        server.AppInfoReceived += OnAppInfo;
        server.ButtonSent += OnButtonSent;
        server.ButtonDropped += OnButtonDropped;
        server.Traffic += OnObcTraffic;

        lock (_gate)
        {
            _server = server;
            _clientSeen = false;
        }

        var listen = await server.StartAsync(cancellationToken).ConfigureAwait(false);
        var startedAt = Now;
        lock (_gate)
        {
            _listen = listen;
            _serverStartedAt = startedAt;
        }

        Raise(new ServerStartedEvent(startedAt, listen));

        lock (_gate)
        {
            _forwarder = new ButtonForwarder(_supervisor.Session, server);
            if (!_clientSeen)
            {
                _hintTimer = _time.CreateTimer(_ => OnHintTimer(server), null, _options.FirewallHintDelay, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private async Task StopServerAsync()
    {
        ObcServer? server;
        lock (_gate)
        {
            server = _server;
            _forwarder?.Dispose();
            _forwarder = null;
            _hintTimer?.Dispose();
            _hintTimer = null;
        }

        if (server is null)
        {
            return;
        }

        await server.DisposeAsync().ConfigureAwait(false);
        server.Warning -= OnServerWarning;
        server.ClientConnected -= OnClientConnected;
        server.ClientDisconnected -= OnClientDisconnected;
        server.AppInfoReceived -= OnAppInfo;
        server.ButtonSent -= OnButtonSent;
        server.ButtonDropped -= OnButtonDropped;
        server.Traffic -= OnObcTraffic;

        bool hintWasShown;
        lock (_gate)
        {
            _server = null;
            _listen = null;
            _serverStartedAt = null;
            hintWasShown = _hintShown;
            _hintShown = false;
        }

        Raise(new ServerStoppedEvent(Now));
        if (hintWasShown)
        {
            Raise(new FirewallHintEvent(Now, Shown: false));
        }
    }

    private void OnHintTimer(ObcServer server)
    {
        lock (_gate)
        {
            if (_server != server || _clientSeen || _hintShown)
            {
                return;
            }

            _hintShown = true;
        }

        Raise(new FirewallHintEvent(Now, Shown: true));
    }

    private void OnClientConnected(object? sender, ObcClientChange client)
    {
        bool clearHint;
        lock (_gate)
        {
            _clientSeen = true;
            _hintTimer?.Dispose();
            _hintTimer = null;
            clearHint = _hintShown;
            _hintShown = false;
        }

        Raise(new ClientConnectedEvent(Now, client));
        if (clearHint)
        {
            Raise(new FirewallHintEvent(Now, Shown: false));
        }
    }

    private void OnClientDisconnected(object? sender, ObcClientChange client) => Raise(new ClientDisconnectedEvent(Now, client));

    private void OnServerWarning(object? sender, string message) => Raise(new ServerWarningEvent(Now, message));

    private void OnAppInfo(object? sender, ObcAppInfo appInfo) => Raise(new AppInfoEvent(Now, appInfo));

    private void OnButtonSent(object? sender, ObcButtonSent sent) => Raise(new ButtonSentEvent(Now, sent));

    private void OnButtonDropped(object? sender, ObcButtonDropped dropped) => Raise(new ButtonDroppedEvent(Now, dropped));

    private void OnObcTraffic(object? sender, ObcTraffic traffic) => Raise(new ObcTrafficEvent(traffic.At, traffic));

    private void OnLinkStateChanged(object? sender, ControllerLinkState state) => Raise(new LinkStateEvent(Now, state, _supervisor.Target));

    private void OnControllerConnected(object? sender, ConnectResult result)
    {
        if (_supervisor.Target is { } address)
        {
            var session = _supervisor.Session;
            Raise(new ControllerConnectedEvent(Now, address, result.Outcome, result.ReceivedBytes, session.BatteryPercent, session.FirmwareRevision, session.FastLinkGranted));
        }
    }

    private void OnControllerDropped(object? sender, DateTimeOffset at)
    {
        var last = _supervisor.Session.LastButtonMessageAt;
        Raise(new ControllerDroppedEvent(at, last is { } l ? at - l : null));
    }

    private void OnSuspending(object? sender, EventArgs e) => _ = SuspendAsync();

    private void OnResumed(object? sender, EventArgs e) => _ = ResumeAsync();

    private void Raise(RuntimeEvent runtimeEvent) => Event?.Invoke(this, runtimeEvent);
}
