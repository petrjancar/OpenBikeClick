using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Tests.TestSupport;
using OpenBikeClick.IntegrationTests.Obc;
using static OpenBikeClick.IntegrationTests.Obc.LoopbackRig;

namespace OpenBikeClick.IntegrationTests.Runtime;

/// <summary>
/// The bridge runtime end to end: the fake controller, the real TCP server on loopback and the test client,
/// on real time (winui-app task 5.2; test scenarios 5 and 10).
/// </summary>
public sealed class RuntimeLoopbackTests : IAsyncDisposable
{
    private const ulong Right = FakeTransport.RightClick;

    private readonly FakeTransport _transport = new();
    private readonly FakePowerEvents _power = new();
    private readonly ConcurrentQueue<RuntimeEvent> _events = new();
    private readonly List<RigClient> _clients = [];
    private readonly int _port = FreePort();
    private readonly BridgeRuntime _runtime;

    public RuntimeLoopbackTests()
    {
        _runtime = new BridgeRuntime(
            _transport,
            new FakeAdapterMonitor(),
            _power,
            () => new ObcServer(new TcpObcListener(), new RecordingAdvertiser(), new ObcServerOptions { DeviceId = "a1b2c3d4e5f6", PreferredPort = _port }, TimeProvider.System),
            TimeProvider.System);
        _runtime.Event += (_, e) => _events.Enqueue(e);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
        {
            await client.DisposeAsync();
        }

        await _runtime.DisposeAsync();
    }

    [Fact]
    public async Task Controller_drop_and_reconnect_keeps_the_client_and_shifts_flow_again()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var first = _transport.AddConnection(Right);
        var second = _transport.AddConnection(Right);
        await StartAsync(Right);
        var client = await ConnectClientAsync(1);
        await ReachAsync(ControllerLinkState.Ready);

        Tap(first, BPressed);
        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x02, 0), await client.NextButtonAsync());

        first.Drop();
        await Eventually.TrueAsync(() => _transport.Log.Count(l => l == $"connect {Right:X}") == 2, "the controller reconnects");
        await ReachAsync(ControllerLinkState.Ready);
        Tap(second, YPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x01, 0), await client.NextButtonAsync());
        Assert.False(client.Disconnected.TryNext(out _));
    }

    [Fact]
    public async Task Suspend_and_resume_let_the_client_reconnect_to_the_new_server()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);
        var afterResume = _transport.AddConnection(Right);
        await StartAsync(Right);
        var client = await ConnectClientAsync(1);
        await ReachAsync(ControllerLinkState.Ready);

        _power.Suspend();
        await client.Disconnected.NextAsync();
        _power.Resume();

        await client.Connected.NextAsync();
        await Eventually.TrueAsync(() => _events.OfType<ClientConnectedEvent>().Count() == 2, "the server attaches the client again");
        await ReachAsync(ControllerLinkState.Ready);
        Tap(afterResume, BPressed);

        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x02, 0), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Presses_without_a_client_are_dropped_with_no_burst_after_it_connects()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var controller = _transport.AddConnection(Right);
        await StartAsync(Right);
        await ReachAsync(ControllerLinkState.Ready);

        Tap(controller, BPressed);
        Tap(controller, BPressed);
        await Eventually.TrueAsync(() => _events.OfType<ButtonDroppedEvent>().Count() == 4, "the presses are dropped");
        Assert.All(_events.OfType<ButtonDroppedEvent>(), d => Assert.Equal("no client connected", d.Dropped.Reason));

        var client = await ConnectClientAsync(1);
        Tap(controller, YPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Client_connecting_before_the_controller_gets_shifts_once_it_is_ready()
    {
        var controller = _transport.AddConnection(Right);
        await StartAsync(Right);
        var client = await ConnectClientAsync(1);
        Assert.Equal(ControllerLinkState.Connecting, _runtime.LinkState);

        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));
        await ReachAsync(ControllerLinkState.Ready);
        Tap(controller, YPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Client_connecting_after_the_controller_gets_shifts()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var controller = _transport.AddConnection(Right);
        await StartAsync(Right);
        await ReachAsync(ControllerLinkState.Ready);

        var client = await ConnectClientAsync(1);
        Tap(controller, BPressed);

        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private static void Tap(FakeConnection controller, byte[] pressed)
    {
        controller.Notify(pressed);
        controller.Notify(Released);
    }

    private async Task StartAsync(ulong target)
    {
        await _runtime.StartAsync(target, TestContext.Current.CancellationToken);
        Assert.Equal(_port, _runtime.ServerPort);
    }

    private async Task<RigClient> ConnectClientAsync(int expectedConnections)
    {
        var options = new ObcClientOptions
        {
            Host = "127.0.0.1",
            Port = _port,
            AppInfo = new ObcAppInfo("obc-test-client", "1.0", [ObcButtons.ShiftUp, ObcButtons.ShiftDown, ObcButtons.SteerLeft, ObcButtons.SteerRight]),
            RetryDelay = TimeSpan.FromMilliseconds(200),
        };
        var client = new RigClient(new ObcClient(new TcpObcConnector(), browser: null, options, TimeProvider.System));
        _clients.Add(client);
        await client.Connected.NextAsync();
        await Eventually.TrueAsync(() => _events.OfType<ClientConnectedEvent>().Count() == expectedConnections, "the server attaches the client");
        return client;
    }

    private Task ReachAsync(ControllerLinkState state) =>
        Eventually.TrueAsync(() => _runtime.LinkState == state, $"the state is {state} (it is {_runtime.LinkState})");
}
