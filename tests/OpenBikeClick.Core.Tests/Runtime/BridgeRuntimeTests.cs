using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Runtime;

public sealed class BridgeRuntimeTests : IAsyncDisposable
{
    private const ulong Right = FakeTransport.RightClick;

    private static readonly byte[] AllReleased = Hex.Parse("23 08 FF FF FF FF 0F");
    private static readonly byte[] BPressed = Hex.Parse("23 08 DF FF FF FF 0F");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport _transport = new();
    private readonly FakeAdapterMonitor _adapter = new();
    private readonly FakePowerEvents _power = new();
    private readonly List<(InMemoryObcListener Listener, RecordingAdvertiser Advertiser)> _servers = [];
    private readonly ConcurrentQueue<RuntimeEvent> _events = new();
    private readonly BridgeRuntime _runtime;

    public BridgeRuntimeTests()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _runtime = new BridgeRuntime(_transport, _adapter, _power, CreateServer, _time);
        _runtime.Event += (_, e) => _events.Enqueue(e);
    }

    private InMemoryObcListener Listener => _servers[^1].Listener;

    public async ValueTask DisposeAsync() => await _runtime.DisposeAsync();

    [Fact]
    public async Task Server_starts_without_waiting_for_the_controller()
    {
        _transport.AdvertiseOnScan.Clear();

        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);

        Assert.Single(_servers);
        Assert.Equal(ObcServiceInfo.DefaultPreferredPort, _runtime.ServerPort);
        Assert.Equal(ObcServiceInfo.DefaultPreferredPort, _runtime.Listen?.Port);
        Assert.Equal(_time.GetUtcNow(), _runtime.ServerStartedAt);
        Assert.NotNull(_servers[0].Advertiser.Current);
        Assert.Equal(ControllerLinkState.Connecting, _runtime.LinkState);
        Assert.Contains(_events, e => e is ServerStartedEvent);
    }

    [Fact]
    public async Task Server_runs_without_a_bluetooth_adapter()
    {
        _adapter.Set(BluetoothAdapterState.Missing);

        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.Unavailable, _runtime.LinkState);
        Assert.Equal(BluetoothAdapterState.Missing, _runtime.Adapter);
        Assert.NotNull(_servers[0].Advertiser.Current);
    }

    [Fact]
    public async Task Shifts_are_forwarded_to_the_client()
    {
        var connection = _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        var client = await ConnectClientAsync();
        await ReachAsync(ControllerLinkState.Ready);
        await DrainStatusAsync(client);

        connection.Notify(AllReleased);
        connection.Notify(BPressed);

        Assert.Equal(ObcMessages.ButtonState(ObcButtons.ShiftDown, pressed: true), await NextButtonAsync(client));
        await Eventually.TrueAsync(() => _events.OfType<ButtonSentEvent>().Any(), "the shift is reported as sent");
        Assert.Contains(_events, e => e is ButtonChangedEvent);
    }

    [Fact]
    public async Task Ready_controller_is_reported_with_its_details()
    {
        _transport.AddConnection(Right);

        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);
        await Eventually.TrueAsync(() => _events.OfType<ControllerConnectedEvent>().Any(), "the connect is reported");

        var connected = Assert.Single(_events.OfType<ControllerConnectedEvent>());
        Assert.Equal(Right, connected.Address);
        Assert.Equal(ConnectOutcome.Ready, connected.Outcome);
        Assert.Equal(FakeConnection.RideOnReply, connected.ReceivedBytes);
        Assert.Equal(Right, _events.OfType<LinkStateEvent>().Last().Target);
        Assert.Equal(true, connected.FastLink);
    }

    [Fact]
    public async Task Link_interval_change_is_reported()
    {
        // 9.5: shifts sometimes felt late, and the log could not show whether Windows slowed the link mid-ride.
        var connection = _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        connection.ChangeInterval(TimeSpan.FromMilliseconds(60));

        await Eventually.TrueAsync(() => _events.OfType<LinkIntervalEvent>().Any(), "the interval change is reported");
        Assert.Equal(TimeSpan.FromMilliseconds(60), Assert.Single(_events.OfType<LinkIntervalEvent>()).Interval);
    }

    [Fact]
    public async Task Drop_is_reported_with_the_time_since_the_last_button()
    {
        var connection = _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);
        connection.Notify(AllReleased);
        _time.Advance(TimeSpan.FromSeconds(61));
        _transport.AdvertiseOnScan.Clear();

        connection.Drop();

        await ReachAsync(ControllerLinkState.Asleep);
        var dropped = Assert.Single(_events.OfType<ControllerDroppedEvent>());
        Assert.Equal(TimeSpan.FromSeconds(61), dropped.SinceLastButton);
    }

    [Fact]
    public async Task Suspend_closes_both_links_and_resume_rebuilds_them()
    {
        var first = _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        var client = await ConnectClientAsync();
        await ReachAsync(ControllerLinkState.Ready);

        _power.Suspend();
        await Eventually.TrueAsync(() => _events.OfType<ServerStoppedEvent>().Any(), "the server stops");

        Assert.True(first.Disposed);
        Assert.True(client.IsDisposed);
        Assert.True(Listener.Disposed);
        Assert.Equal(1, _servers[0].Advertiser.Unregistrations);
        Assert.Null(_runtime.ServerPort);
        Assert.Null(_runtime.Listen);
        Assert.Null(_runtime.ServerStartedAt);
        Assert.Equal(ControllerLinkState.NoController, _runtime.LinkState);

        _power.Resume();
        await ReachAsync(ControllerLinkState.Ready);
        await Eventually.TrueAsync(() => _servers.Count == 2 && _runtime.ServerPort is not null, "a new server runs");

        Assert.NotNull(_servers[1].Advertiser.Current);
        Assert.Equal(Right, _runtime.Target);
        Assert.Equal([true, false], _events.OfType<PowerEvent>().Select(p => p.Suspending));
    }

    [Fact]
    public async Task Waiting_for_the_user_starts_the_server_without_connecting()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);

        await _runtime.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        Assert.NotNull(_runtime.ServerPort);
        Assert.Equal(ControllerLinkState.WaitingForConnect, _runtime.LinkState);
        Assert.Equal(Right, _runtime.Target);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Connect_after_waiting_connects_the_controller()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        await _runtime.ConnectAsync();

        await ReachAsync(ControllerLinkState.Ready);
    }

    [Fact]
    public async Task Resume_before_the_first_connect_keeps_waiting()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        await _runtime.SuspendAsync();
        await _runtime.ResumeAsync();

        Assert.Equal(2, _servers.Count);
        Assert.NotNull(_runtime.ServerPort);
        Assert.Equal(ControllerLinkState.WaitingForConnect, _runtime.LinkState);
        Assert.Equal(Right, _runtime.Target);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Resume_after_a_manual_connect_reconnects()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);
        await _runtime.ConnectAsync();
        await ReachAsync(ControllerLinkState.Ready);

        await _runtime.SuspendAsync();
        await _runtime.ResumeAsync();

        await ReachAsync(ControllerLinkState.Ready);
        Assert.Equal(2, _transport.Log.Count(l => l == $"connect {Right:X}"));
    }

    [Fact]
    public async Task Second_resume_is_ignored()
    {
        _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        await _runtime.SuspendAsync();

        var resumes = new[] { _runtime.ResumeAsync(), _runtime.ResumeAsync() };
        await Task.WhenAll(resumes);
        await _runtime.ResumeAsync();

        Assert.Equal(2, _servers.Count);
        Assert.Single(_events.OfType<PowerEvent>(), p => !p.Suspending);
    }

    [Fact]
    public async Task Suspend_twice_and_resume_without_suspend_do_nothing()
    {
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);

        await _runtime.ResumeAsync();
        await _runtime.SuspendAsync();
        await _runtime.SuspendAsync();

        Assert.Single(_servers);
        Assert.Single(_events.OfType<PowerEvent>());
    }

    [Fact]
    public async Task Firewall_hint_shows_after_two_minutes_without_a_client()
    {
        _transport.AdvertiseOnScan.Clear();
        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);

        _time.Advance(TimeSpan.FromMinutes(2) - TimeSpan.FromSeconds(1));
        Assert.False(_runtime.FirewallHintShown);
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.True(_runtime.FirewallHintShown);
        Assert.Equal([true], _events.OfType<FirewallHintEvent>().Select(h => h.Shown));
    }

    [Fact]
    public async Task Client_connecting_clears_the_firewall_hint()
    {
        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromMinutes(2));

        await ConnectClientAsync();

        await Eventually.TrueAsync(() => !_runtime.FirewallHintShown, "the hint is cleared");
        Assert.Equal([true, false], _events.OfType<FirewallHintEvent>().Select(h => h.Shown));
    }

    [Fact]
    public async Task Client_connecting_in_time_prevents_the_firewall_hint()
    {
        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);
        var client = await ConnectClientAsync();
        client.Close();
        await Eventually.TrueAsync(() => _events.OfType<ClientDisconnectedEvent>().Any(), "the client leaves");

        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.False(_runtime.FirewallHintShown);
        Assert.DoesNotContain(_events, e => e is FirewallHintEvent);
    }

    [Fact]
    public async Task Suspend_clears_the_hint_and_resume_restarts_its_timer()
    {
        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromMinutes(2));

        await _runtime.SuspendAsync();
        Assert.False(_runtime.FirewallHintShown);
        await _runtime.ResumeAsync();
        _time.Advance(TimeSpan.FromMinutes(2));

        Assert.True(_runtime.FirewallHintShown);
        Assert.Equal([true, false, true], _events.OfType<FirewallHintEvent>().Select(h => h.Shown));
    }

    [Fact]
    public async Task Port_in_use_is_reported_as_a_warning()
    {
        _transport.AdvertiseOnScan.Clear();
        _nextListenResult = new ListenResult(51234, ObcServiceInfo.DefaultPreferredPort, PreferredPortInUse: true);

        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);

        Assert.Equal(51234, _runtime.ServerPort);
        Assert.Contains(_events, e => e is ServerWarningEvent { Message: "Port 47811 is in use" });
    }

    [Fact]
    public async Task Stop_closes_everything_and_start_twice_is_refused()
    {
        var connection = _transport.AddConnection(Right);
        await _runtime.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _runtime.StartAsync(Right, TestContext.Current.CancellationToken));
        await _runtime.StopAsync();

        Assert.True(connection.Disposed);
        Assert.True(Listener.Disposed);
        _power.Resume();
        Assert.Single(_servers);
    }

    [Fact]
    public async Task Target_change_and_retry_reach_the_supervisor()
    {
        _transport.ConnectThrows = true;
        await _runtime.StartAsync(null, TestContext.Current.CancellationToken);

        await _runtime.SetTargetAsync(Right);
        await ReachAsync(ControllerLinkState.ConnectFailed);
        Assert.Contains(_events, e => e is ConnectFailedEvent { Delay.Seconds: 2 });
        _transport.ConnectThrows = false;
        _transport.AddConnection(Right);
        _runtime.Retry();

        await ReachAsync(ControllerLinkState.Ready);
        Assert.Equal(Right, _runtime.Target);
    }

    private ListenResult? _nextListenResult;

    private ObcServer CreateServer()
    {
        var listener = new InMemoryObcListener();
        if (_nextListenResult is { } result)
        {
            listener.OnStart = _ => result;
        }

        var advertiser = new RecordingAdvertiser();
        _servers.Add((listener, advertiser));
        return new ObcServer(listener, advertiser, new ObcServerOptions { DeviceId = "TEST" }, _time);
    }

    private async Task<FakeObcConnection> ConnectClientAsync()
    {
        var client = Listener.Connect();
        await Eventually.TrueAsync(() => _events.OfType<ClientConnectedEvent>().Count(c => c.Client.RemoteEndPoint == client.RemoteEndPoint) == 1, "the client is accepted");
        return client;
    }

    /// <summary>Reads Device Status messages until none is waiting.</summary>
    private static async Task DrainStatusAsync(FakeObcConnection client)
    {
        await Task.Delay(50, TestContext.Current.CancellationToken);
        while (client.TryNext(out _))
        {
        }
    }

    private static async Task<byte[]> NextButtonAsync(FakeObcConnection client)
    {
        while (true)
        {
            var message = await client.NextAsync();
            if (message[0] == ObcMessages.ButtonState(ObcButtons.ShiftDown, true)[0])
            {
                return message;
            }
        }
    }

    private Task ReachAsync(ControllerLinkState state) =>
        Eventually.TrueAsync(() => _runtime.LinkState == state, $"the state is {state} (it is {_runtime.LinkState})");
}
