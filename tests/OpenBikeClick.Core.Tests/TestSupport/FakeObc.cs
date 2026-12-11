using System.Threading.Channels;
using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>An in-memory OBC listener: <see cref="Connect"/> plays a client connecting.</summary>
internal sealed class InMemoryObcListener : IObcListener
{
    private readonly Channel<FakeObcConnection> _pending = Channel.CreateUnbounded<FakeObcConnection>();
    private int _connections;

    /// <summary>What <see cref="Start"/> reports; by default the preferred port, free.</summary>
    public Func<int, ListenResult> OnStart { get; set; } = port => new ListenResult(port, port, PreferredPortInUse: false);

    public int? StartedOn { get; private set; }

    public bool Disposed { get; private set; }

    /// <summary>Makes the next accept throw once, as a transient failure.</summary>
    public Exception? NextAcceptFailure { get; set; }

    public ListenResult Start(int preferredPort)
    {
        StartedOn = preferredPort;
        return OnStart(preferredPort);
    }

    public FakeObcConnection Connect()
    {
        var connection = new FakeObcConnection($"192.168.1.{++_connections}:5000");
        _pending.Writer.TryWrite(connection);
        return connection;
    }

    public async ValueTask<IObcConnection> AcceptAsync(CancellationToken cancellationToken)
    {
        if (NextAcceptFailure is { } failure)
        {
            NextAcceptFailure = null;
            throw failure;
        }

        return await _pending.Reader.ReadAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        _pending.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}

/// <summary>An in-memory client connection; the test plays the client.</summary>
internal sealed class FakeObcConnection(string remoteEndPoint) : IObcConnection
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private readonly Channel<byte[]> _toServer = Channel.CreateUnbounded<byte[]>();
    private readonly Channel<byte[]> _fromServer = Channel.CreateUnbounded<byte[]>();
    private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stalled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string RemoteEndPoint { get; } = remoteEndPoint;

    /// <summary>When set, server writes throw this.</summary>
    public Exception? WriteFailure { get; set; }

    /// <summary>When set, server writes never complete (until cancelled).</summary>
    public bool StallWrites { get; set; }

    public bool IsDisposed => _disposed.Task.IsCompleted;

    /// <summary>The client sends bytes to the server.</summary>
    public void Send(byte[] data) => _toServer.Writer.TryWrite(data);

    /// <summary>The client closes the connection: the server's next read returns 0.</summary>
    public void Close() => _toServer.Writer.TryComplete();

    /// <summary>Makes the server's read fail.</summary>
    public void FailRead(Exception exception) => _toServer.Writer.TryComplete(exception);

    /// <summary>The next message the server wrote.</summary>
    public async Task<byte[]> NextAsync() =>
        await _fromServer.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(Timeout, TestContext.Current.CancellationToken);

    public bool TryNext(out byte[] message) => _fromServer.Reader.TryRead(out message!);

    /// <summary>Completes once a write has started stalling.</summary>
    public Task WhenWriteStalledAsync() => _stalled.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

    public Task WhenDisposedAsync() => _disposed.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        if (!await _toServer.Reader.WaitToReadAsync(cancellationToken))
        {
            return 0;
        }

        var data = await _toServer.Reader.ReadAsync(cancellationToken);
        data.CopyTo(buffer);
        return data.Length;
    }

    public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        if (WriteFailure is { } failure)
        {
            throw failure;
        }

        if (StallWrites)
        {
            _stalled.TrySetResult();
            await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
        }

        _fromServer.Writer.TryWrite(data.ToArray());
    }

    public ValueTask DisposeAsync()
    {
        _toServer.Writer.TryComplete();
        _disposed.TrySetResult();
        return ValueTask.CompletedTask;
    }
}

/// <summary>Records mDNS registrations.</summary>
internal sealed class RecordingAdvertiser : IServiceAdvertiser
{
    public ServiceAdvertisement? Current { get; private set; }

    public List<ServiceAdvertisement> Registered { get; } = [];

    public int Unregistrations { get; private set; }

    public Exception? RegisterFailure { get; set; }

    public Exception? UnregisterFailure { get; set; }

    public Task RegisterAsync(ServiceAdvertisement advertisement, CancellationToken cancellationToken)
    {
        if (RegisterFailure is { } failure)
        {
            return Task.FromException(failure);
        }

        Current = advertisement;
        Registered.Add(advertisement);
        return Task.CompletedTask;
    }

    public Task UnregisterAsync()
    {
        Unregistrations++;
        Current = null;
        return UnregisterFailure is { } failure ? Task.FromException(failure) : Task.CompletedTask;
    }
}

/// <summary>Collects events raised on other threads, so tests can wait for them.</summary>
internal sealed class EventRecorder<T>
{
    private readonly Channel<T> _events = Channel.CreateUnbounded<T>();

    public void Add(T value) => _events.Writer.TryWrite(value);

    public void Handler(object? sender, T value) => Add(value);

    public async Task<T> NextAsync() =>
        await _events.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

    public bool TryNext(out T value) => _events.Reader.TryRead(out value!);
}

/// <summary>Hands the client in-memory connections, or refuses; the test plays the server on each connection.</summary>
internal sealed class FakeObcConnector : IObcConnector
{
    private readonly Channel<(string Host, int Port)> _attempts = Channel.CreateUnbounded<(string Host, int Port)>();

    /// <summary>Outcomes for the next attempts, in order; when empty, attempts are refused.</summary>
    public Queue<FakeObcConnection?> Outcomes { get; } = new();

    public async Task<(string Host, int Port)> NextAttemptAsync() =>
        await _attempts.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

    public ValueTask<IObcConnection> ConnectAsync(string host, int port, CancellationToken cancellationToken)
    {
        _attempts.Writer.TryWrite((host, port));
        return Outcomes.TryDequeue(out var connection) && connection is not null
            ? ValueTask.FromResult<IObcConnection>(connection)
            : ValueTask.FromException<IObcConnection>(new IOException("connection refused"));
    }
}

/// <summary>Returns a fixed list of services.</summary>
internal sealed class FakeServiceBrowser : IServiceBrowser
{
    public List<DiscoveredService> Services { get; } = [];

    public List<(string ServiceType, TimeSpan Duration)> Browses { get; } = [];

    public Task<IReadOnlyList<DiscoveredService>> BrowseAsync(string serviceType, TimeSpan duration, CancellationToken cancellationToken)
    {
        Browses.Add((serviceType, duration));
        return Task.FromResult<IReadOnlyList<DiscoveredService>>([.. Services]);
    }
}
