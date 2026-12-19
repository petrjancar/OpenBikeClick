namespace OpenBikeClick.Core.Controllers;

/// <summary>What the app shows about the controller link (winui-app design D2).</summary>
public enum ControllerLinkState
{
    /// <summary>No controller is chosen.</summary>
    NoController,

    /// <summary>No Bluetooth adapter, or its radio is off.</summary>
    Unavailable,

    /// <summary>Waiting for the controller after start or a target change, or connecting and handshaking.</summary>
    Connecting,

    /// <summary>Waiting for the controller to advertise again after it dropped the link.</summary>
    Asleep,

    Ready,

    /// <summary>Connected, but the handshake was not answered.</summary>
    HandshakeFailed,

    /// <summary>The last connect failed; waiting before the next attempt.</summary>
    ConnectFailed,

    /// <summary>A controller is chosen, and the app waits for the user before the first connect (manual-connect design D2).</summary>
    WaitingForConnect,
}

/// <summary>
/// Keeps the chosen controller connected without user action (FR-9, FR-10, winui-app design D2): it waits for
/// the controller without limit, connects with the fast link, retries failed connects with back-off,
/// reconnects at once after a drop, and pauses while Bluetooth is missing or off. It never resets the
/// controller to keep it awake.
/// </summary>
public sealed class ControllerSupervisor : IAsyncDisposable
{
    /// <summary>Waits between failed connects: 2, 5, 10, then every 30 s.</summary>
    public static readonly IReadOnlyList<TimeSpan> RetryDelays =
        [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)];

    private readonly ControllerSession _session;
    private readonly IBluetoothAdapterMonitor _adapter;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _restart = new(1, 1);
    private readonly Lock _gate = new();

    private ulong? _target;
    private bool _waitForUser;
    private bool _started;
    private bool _disposed;
    private int _generation;
    private ControllerLinkState _state = ControllerLinkState.NoController;
    private CancellationTokenSource? _loopCancel;
    private Task _loop = Task.CompletedTask;
    private TaskCompletionSource _retry = NewSignal();

    /// <summary>Creates the supervisor and its session: fast link on, no idle reset (the controller may sleep).</summary>
    public ControllerSupervisor(IControllerTransport transport, IBluetoothAdapterMonitor adapter, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(adapter);
        ArgumentNullException.ThrowIfNull(time);
        _session = new ControllerSession(transport, time, new ControllerSessionOptions { FastLink = true });
        _adapter = adapter;
        _time = time;
        _session.StateChanged += OnSessionStateChanged;
        _adapter.StateChanged += OnAdapterStateChanged;
    }

    /// <summary>Raised on every change of <see cref="State"/>, possibly on a background thread.</summary>
    public event EventHandler<ControllerLinkState>? StateChanged;

    /// <summary>Raised when a sleeping controller advertises again; the press that woke it is lost.</summary>
    public event EventHandler<DateTimeOffset>? Woke;

    /// <summary>Raised when a connect ends with the controller connected: ready, or with the handshake unanswered.</summary>
    public event EventHandler<ConnectResult>? Connected;

    /// <summary>Raised when a connect fails, with the delay until the next attempt.</summary>
    public event EventHandler<TimeSpan>? RetryScheduled;

    /// <summary>Raised when the Bluetooth adapter's state changes, possibly on a background thread.</summary>
    public event EventHandler<BluetoothAdapterState>? AdapterChanged;

    /// <summary>The session the supervisor drives; subscribe to its button, battery and traffic events.</summary>
    public ControllerSession Session => _session;

    public ControllerLinkState State
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>The address of the chosen controller, or <c>null</c> when none is chosen.</summary>
    public ulong? Target
    {
        get
        {
            lock (_gate)
            {
                return _target;
            }
        }
    }

    public BluetoothAdapterState Adapter => _adapter.State;

    /// <summary>True while the app waits for the user before connecting <see cref="Target"/>.</summary>
    public bool IsWaitingForUser
    {
        get
        {
            lock (_gate)
            {
                return _waitForUser;
            }
        }
    }

    /// <summary>Reads the adapter and starts keeping <paramref name="target"/> connected.</summary>
    public Task StartAsync(ulong? target, CancellationToken cancellationToken) => StartAsync(target, waitForUser: false, cancellationToken);

    /// <summary>Connects the chosen controller after <see cref="StartAsync(ulong?, bool, CancellationToken)"/> waited for the user.</summary>
    public Task ConnectAsync() => SetTargetAsync(Target);

    /// <summary>
    /// Reads the adapter and starts keeping <paramref name="target"/> connected, or with <paramref name="waitForUser"/>
    /// waits for <see cref="ConnectAsync"/> first.
    /// </summary>
    public async Task StartAsync(ulong? target, bool waitForUser, CancellationToken cancellationToken)
    {
        await _adapter.StartAsync(cancellationToken).ConfigureAwait(false);
        lock (_gate)
        {
            _target = target;
            _waitForUser = waitForUser;
            _started = true;
        }

        await RestartAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Chooses another controller (connect) or none (forget); the current link is closed first (FR-8). Either ends a wait
    /// for the user.
    /// </summary>
    public Task SetTargetAsync(ulong? address)
    {
        lock (_gate)
        {
            _target = address;
            _waitForUser = false;
        }

        return RestartAsync();
    }

    /// <summary>Skips the wait after a failed connect ("Try again").</summary>
    public void Retry()
    {
        lock (_gate)
        {
            _retry.TrySetResult();
        }
    }

    /// <summary>Closes the link and stops reconnecting.</summary>
    public async Task StopAsync()
    {
        lock (_gate)
        {
            _started = false;
        }

        await RestartAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        _adapter.StateChanged -= OnAdapterStateChanged;
        await StopAsync().ConfigureAwait(false);
        _session.StateChanged -= OnSessionStateChanged;
        await _session.DisposeAsync().ConfigureAwait(false);
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static TimeSpan RetryDelay(int failures) => RetryDelays[Math.Min(failures, RetryDelays.Count) - 1];

    /// <summary>Ends the current loop and closes the link, then starts again from the current target and adapter.</summary>
    private async Task RestartAsync()
    {
        await _restart.WaitAsync().ConfigureAwait(false);
        try
        {
            CancellationTokenSource? cancel;
            Task loop;
            lock (_gate)
            {
                _generation++;
                cancel = _loopCancel;
                loop = _loop;
                _loopCancel = null;
            }

            if (cancel is not null)
            {
                await cancel.CancelAsync().ConfigureAwait(false);
                await loop.ConfigureAwait(false);
                cancel.Dispose();
            }

            await _session.DisconnectAsync().ConfigureAwait(false);

            ulong? target;
            bool started;
            bool waitForUser;
            int generation;
            lock (_gate)
            {
                target = _target;
                started = _started;
                waitForUser = _waitForUser;
                generation = _generation;
            }

            if (!started || target is not { } address)
            {
                SetState(ControllerLinkState.NoController);
                return;
            }

            if (_adapter.State != BluetoothAdapterState.On)
            {
                SetState(ControllerLinkState.Unavailable);
                return;
            }

            if (waitForUser)
            {
                SetState(ControllerLinkState.WaitingForConnect);
                return;
            }

            // Report Connecting before the loop runs, so the state never reads "No controller" while a controller is chosen.
            SetState(ControllerLinkState.Connecting, generation);
            var next = new CancellationTokenSource();
            lock (_gate)
            {
                _loopCancel = next;
                _loop = Task.Run(() => RunAsync(address, generation, next.Token), CancellationToken.None);
            }
        }
        finally
        {
            _restart.Release();
        }
    }

    private async Task RunAsync(ulong address, int generation, CancellationToken cancellationToken)
    {
        var asleep = false;
        var failures = 0;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                SetState(asleep ? ControllerLinkState.Asleep : ControllerLinkState.Connecting, generation);

                var dropped = NewSignal();
                void OnDropped(object? sender, DateTimeOffset at) => dropped.TrySetResult();
                _session.Disconnected += OnDropped;
                try
                {
                    ConnectResult result;
                    try
                    {
                        result = await _session.ConnectAsync(address, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // For example the watcher cannot start while the radio changes state; retry with back-off.
                        result = new ConnectResult(ConnectOutcome.ConnectFailed, ControllerSession.ConnectFailedMessage, []);
                    }

                    switch (result.Outcome)
                    {
                        case ConnectOutcome.NotFound:
                            // The advertisement wait is bounded; keep waiting without limit (FR-10).
                            continue;

                        case ConnectOutcome.ConnectFailed:
                            failures++;
                            asleep = false;
                            await WaitBeforeRetryAsync(RetryDelay(failures), generation, cancellationToken).ConfigureAwait(false);
                            continue;

                        default:
                            failures = 0;
                            Connected?.Invoke(this, result);
                            await dropped.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                            asleep = true;
                            continue;
                    }
                }
                finally
                {
                    _session.Disconnected -= OnDropped;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Restarted or stopped; the restart closes the session.
        }
    }

    private async Task WaitBeforeRetryAsync(TimeSpan delay, int generation, CancellationToken cancellationToken)
    {
        Task retry;
        lock (_gate)
        {
            _retry = NewSignal();
            retry = _retry.Task;
        }

        // Start the timer before reporting, so a listener that advances time cannot miss it.
        var wait = Task.Delay(delay, _time, cancellationToken);
        SetState(ControllerLinkState.ConnectFailed, generation);
        RetryScheduled?.Invoke(this, delay);
        await Task.WhenAny(wait, retry).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private void OnSessionStateChanged(object? sender, ControllerSessionState sessionState)
    {
        bool woke = false;
        ControllerLinkState? next;
        lock (_gate)
        {
            if (_loopCancel is null)
            {
                return;
            }

            next = sessionState switch
            {
                ControllerSessionState.Connecting or ControllerSessionState.Handshaking => ControllerLinkState.Connecting,
                ControllerSessionState.Ready => ControllerLinkState.Ready,
                ControllerSessionState.HandshakeFailed => ControllerLinkState.HandshakeFailed,
                _ => null,
            };

            woke = _state == ControllerLinkState.Asleep && sessionState == ControllerSessionState.Connecting;
        }

        if (woke)
        {
            Woke?.Invoke(this, _time.GetUtcNow());
        }

        if (next is { } state)
        {
            SetState(state);
        }
    }

    private void OnAdapterStateChanged(object? sender, BluetoothAdapterState state)
    {
        AdapterChanged?.Invoke(this, state);
        bool started;
        lock (_gate)
        {
            started = _started && !_disposed;
        }

        if (started)
        {
            _ = RestartAsync();
        }
    }

    /// <summary>Sets the state unless a restart has begun since <paramref name="generation"/>.</summary>
    private void SetState(ControllerLinkState state, int? generation = null)
    {
        lock (_gate)
        {
            if ((generation is { } g && g != _generation) || _state == state)
            {
                return;
            }

            _state = state;
        }

        StateChanged?.Invoke(this, state);
    }
}
