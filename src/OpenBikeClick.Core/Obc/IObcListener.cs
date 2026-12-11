namespace OpenBikeClick.Core.Obc;

/// <summary>The port the server listens on, and whether the preferred port was taken (design D5).</summary>
public sealed record ListenResult(int Port, int PreferredPort, bool PreferredPortInUse);

/// <summary>Accepts OBC client connections. The production adapter is <c>TcpObcListener</c>.</summary>
public interface IObcListener : IAsyncDisposable
{
    /// <summary>Starts listening on every local interface, on the preferred port or else on a free one.</summary>
    ListenResult Start(int preferredPort);

    /// <summary>Waits for the next client; throws <see cref="OperationCanceledException"/> or <see cref="ObjectDisposedException"/> once stopped.</summary>
    ValueTask<IObcConnection> AcceptAsync(CancellationToken cancellationToken);
}

/// <summary>One client connection: a byte stream in each direction.</summary>
public interface IObcConnection : IAsyncDisposable
{
    /// <summary>The client's address, for display.</summary>
    string RemoteEndPoint { get; }

    /// <summary>Reads available bytes; 0 means the client closed the connection.</summary>
    ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken);

    /// <summary>Writes one message in one write.</summary>
    ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken);
}
