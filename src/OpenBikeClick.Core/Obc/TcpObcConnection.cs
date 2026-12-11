using System.Net;
using System.Net.Sockets;

namespace OpenBikeClick.Core.Obc;

/// <summary>An OBC connection over a connected TCP socket, used by both the listener and the connector.</summary>
internal sealed class TcpObcConnection(Socket socket) : IObcConnection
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

    /// <summary>
    /// Closes the connection cleanly: the peer reads everything sent so far and then the end of the stream.
    /// Windows resets a connection that is shut down for receiving or closed while received bytes are still unread,
    /// and a reset can make the peer drop data it has not read yet, so the unread bytes are discarded first.
    /// </summary>
    public ValueTask DisposeAsync()
    {
        try
        {
            socket.Shutdown(SocketShutdown.Send);
            DiscardUnread();
        }
        catch (SocketException)
        {
            // Already reset by the peer.
        }

        socket.Dispose();
        return ValueTask.CompletedTask;
    }

    private void DiscardUnread()
    {
        // Non-blocking, so a read loop that takes the bytes first cannot leave this waiting; bounded, so a peer that
        // keeps sending cannot hold the close up.
        socket.Blocking = false;
        var scratch = new byte[1024];
        for (var i = 0; i < 64 && socket.Receive(scratch, SocketFlags.None, out _) > 0; i++)
        {
        }
    }

    private static string Describe(EndPoint? endPoint) => endPoint switch
    {
        IPEndPoint ip when ip.Address.IsIPv4MappedToIPv6 => new IPEndPoint(ip.Address.MapToIPv4(), ip.Port).ToString(),
        null => "unknown",
        _ => endPoint.ToString() ?? "unknown",
    };
}
