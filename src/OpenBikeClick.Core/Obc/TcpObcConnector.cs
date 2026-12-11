using System.Net.Sockets;

namespace OpenBikeClick.Core.Obc;

/// <summary>Opens a client connection to an OBC server (the MyWhoosh side).</summary>
public interface IObcConnector
{
    ValueTask<IObcConnection> ConnectAsync(string host, int port, CancellationToken cancellationToken);
}

/// <summary>Connects over TCP, sending each write at once.</summary>
public sealed class TcpObcConnector : IObcConnector
{
    public async ValueTask<IObcConnection> ConnectAsync(string host, int port, CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
            return new TcpObcConnection(socket);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
