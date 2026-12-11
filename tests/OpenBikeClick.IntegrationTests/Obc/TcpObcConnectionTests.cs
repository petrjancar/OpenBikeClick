using System.Net;
using System.Net.Sockets;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.IntegrationTests.Obc;

/// <summary>The TCP connection adapter on real loopback sockets.</summary>
public sealed class TcpObcConnectionTests : IDisposable
{
    private readonly Socket _listener = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    private readonly Socket _peer = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    private Socket? _accepted;

    public void Dispose()
    {
        _accepted?.Dispose();
        _peer.Dispose();
        _listener.Dispose();
    }

    [Fact]
    public async Task Closing_with_unread_bytes_ends_the_stream_instead_of_resetting()
    {
        var accepted = await ConnectAsync();
        var connection = new TcpObcConnection(accepted);
        await _peer.SendAsync(Hex.Parse("01 02 03"), SocketFlags.None, TestContext.Current.CancellationToken);
        await Eventually.TrueAsync(() => accepted.Available == 3, "the bytes are waiting unread");

        await connection.WriteAsync(Hex.Parse("0A 0B"), TestContext.Current.CancellationToken);
        await connection.DisposeAsync();

        Assert.Equal(Hex.Parse("0A 0B"), await ReceiveToEndAsync());
    }

    private async Task<Socket> ConnectAsync()
    {
        _listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        _listener.Listen();
        await _peer.ConnectAsync(_listener.LocalEndPoint!, TestContext.Current.CancellationToken);
        _accepted = await _listener.AcceptAsync(TestContext.Current.CancellationToken);
        return _accepted;
    }

    /// <summary>Everything the peer receives until the end of the stream; a reset fails the test.</summary>
    private async Task<byte[]> ReceiveToEndAsync()
    {
        var received = new List<byte>();
        var buffer = new byte[64];
        int read;
        while ((read = await _peer.ReceiveAsync(buffer, SocketFlags.None, TestContext.Current.CancellationToken)) > 0)
        {
            received.AddRange(buffer.AsSpan(0, read));
        }

        return [.. received];
    }
}
