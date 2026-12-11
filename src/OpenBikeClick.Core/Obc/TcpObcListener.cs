using System.Net;
using System.Net.Sockets;

namespace OpenBikeClick.Core.Obc;

/// <summary>
/// Listens for OBC clients on every local interface (IPv6 dual-mode, so IPv4 too), on the preferred port or else on
/// a free one. Accepted sockets send each write at once and detect dead peers with TCP keep-alive (design D5).
/// </summary>
public sealed class TcpObcListener : IObcListener
{
    private const int KeepAliveIdleSeconds = 10;
    private const int KeepAliveIntervalSeconds = 2;
    private const int KeepAliveProbes = 5;

    private Socket? _socket;

    public ListenResult Start(int preferredPort)
    {
        if (_socket is not null)
        {
            throw new InvalidOperationException("The listener is already started.");
        }

        var preferredPortInUse = false;
        Socket socket;
        try
        {
            socket = Bind(preferredPort);
        }
        catch (SocketException exception) when (exception.SocketErrorCode == SocketError.AddressAlreadyInUse && preferredPort != 0)
        {
            preferredPortInUse = true;
            socket = Bind(0);
        }

        socket.Listen();
        _socket = socket;
        return new ListenResult(((IPEndPoint)socket.LocalEndPoint!).Port, preferredPort, preferredPortInUse);
    }

    public async ValueTask<IObcConnection> AcceptAsync(CancellationToken cancellationToken)
    {
        var listening = _socket ?? throw new InvalidOperationException("The listener is not started.");
        var socket = await listening.AcceptAsync(cancellationToken).ConfigureAwait(false);
        socket.NoDelay = true;
        socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, KeepAliveIdleSeconds);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, KeepAliveIntervalSeconds);
        socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, KeepAliveProbes);
        return new TcpObcConnection(socket);
    }

    public ValueTask DisposeAsync()
    {
        _socket?.Dispose();
        return ValueTask.CompletedTask;
    }

    private static Socket Bind(int port)
    {
        var socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp)
        {
            DualMode = true,
            ExclusiveAddressUse = true,
        };
        try
        {
            socket.Bind(new IPEndPoint(IPAddress.IPv6Any, port));
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private sealed class TcpObcConnection(Socket socket) : IObcConnection
    {
        public string RemoteEndPoint { get; } = Describe(socket.RemoteEndPoint);

        public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken) =>
            socket.ReceiveAsync(buffer, SocketFlags.None, cancellationToken);

        public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
        {
            while (!data.IsEmpty)
            {
                var sent = await socket.SendAsync(data, SocketFlags.None, cancellationToken).ConfigureAwait(false);
                data = data[sent..];
            }
        }

        public ValueTask DisposeAsync()
        {
            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (SocketException)
            {
                // Already reset by the peer.
            }

            socket.Dispose();
            return ValueTask.CompletedTask;
        }

        private static string Describe(EndPoint? endPoint) => endPoint switch
        {
            IPEndPoint ip when ip.Address.IsIPv4MappedToIPv6 => new IPEndPoint(ip.Address.MapToIPv4(), ip.Port).ToString(),
            null => "unknown",
            _ => endPoint.ToString() ?? "unknown",
        };
    }
}
