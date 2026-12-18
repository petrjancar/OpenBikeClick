using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Controllers;

public sealed class ControllerSupervisorTests : IAsyncDisposable
{
    private const ulong Right = FakeTransport.RightClick;
    private const ulong Other = 0xC1_00_00_00_00_03;

    private static readonly byte[] AllReleased = Hex.Parse("23 08 FF FF FF FF 0F");
    private static readonly byte[] BPressed = Hex.Parse("23 08 DF FF FF FF 0F");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport _transport = new();
    private readonly FakeAdapterMonitor _adapter = new();
    private readonly ConcurrentQueue<ControllerLinkState> _states = new();
    private readonly ConcurrentQueue<TimeSpan> _retries = new();
    private readonly ConcurrentQueue<DateTimeOffset> _wakes = new();
    private readonly ControllerSupervisor _supervisor;

    public ControllerSupervisorTests()
    {
        _supervisor = new ControllerSupervisor(_transport, _adapter, _time);
        _supervisor.StateChanged += (_, s) => _states.Enqueue(s);
        _supervisor.RetryScheduled += (_, d) => _retries.Enqueue(d);
        _supervisor.Woke += (_, at) => _wakes.Enqueue(at);
    }

    public async ValueTask DisposeAsync() => await _supervisor.DisposeAsync();

    [Fact]
    public async Task No_target_shows_no_controller_and_does_not_scan()
    {
        await _supervisor.StartAsync(null, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Target_connects_with_the_fast_link_and_shows_ready()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var connection = _transport.AddConnection(Right);

        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        Assert.Equal(1, connection.FastLinkRequests);
        Assert.Equal(Right, _supervisor.Target);
        Assert.Equal([ControllerLinkState.Connecting, ControllerLinkState.Ready], _states);
    }

    [Fact]
    public async Task Waits_for_the_controller_without_limit()
    {
        var connection = _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ScanStartsAsync(1);

        for (var wait = 2; wait <= 4; wait++)
        {
            await AdvanceUntilScanStartsAsync(wait);
            Assert.Equal(ControllerLinkState.Connecting, _supervisor.State);
        }

        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));
        await ReachAsync(ControllerLinkState.Ready);
        Assert.False(connection.Disposed);
    }

    [Fact]
    public async Task Failed_connects_back_off_two_five_ten_then_thirty_seconds()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.ConnectThrows = true;
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);

        TimeSpan[] expected = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30)];
        for (var i = 0; i < expected.Length; i++)
        {
            await Eventually.TrueAsync(() => _retries.Count == i + 1, $"retry {i + 1} is scheduled");
            Assert.Equal(ControllerLinkState.ConnectFailed, _supervisor.State);
            Assert.Equal(expected[i], _retries.Last());

            _time.Advance(expected[i] - TimeSpan.FromMilliseconds(1));
            await Task.Delay(20, TestContext.Current.CancellationToken);
            Assert.Equal(i + 1, ConnectAttempts());
            _time.Advance(TimeSpan.FromMilliseconds(1));
        }
    }

    [Fact]
    public async Task Try_again_skips_the_wait()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.ConnectThrows = true;
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.ConnectFailed);

        _transport.ConnectThrows = false;
        _transport.AddConnection(Right);
        _supervisor.Retry();

        await ReachAsync(ControllerLinkState.Ready);
    }

    [Fact]
    public async Task Success_after_failures_resets_the_back_off()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.ConnectThrows = true;
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.ConnectFailed);
        _transport.ConnectThrows = false;
        var first = _transport.AddConnection(Right);
        _supervisor.Retry();
        await ReachAsync(ControllerLinkState.Ready);

        _transport.ConnectThrows = true;
        first.Drop();

        await Eventually.TrueAsync(() => _retries.Count == 2, "the second retry is scheduled");
        Assert.Equal(TimeSpan.FromSeconds(2), _retries.Last());
    }

    [Fact]
    public async Task Drop_from_ready_shows_asleep_and_reconnects_when_it_wakes()
    {
        var first = _transport.AddConnection(Right);
        var second = _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ScanStartsAsync(1);
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));
        await ReachAsync(ControllerLinkState.Ready);

        first.Drop();
        await ReachAsync(ControllerLinkState.Asleep);
        await ScanStartsAsync(2);
        Assert.Empty(_wakes);

        _time.Advance(TimeSpan.FromSeconds(12));
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));
        await ReachAsync(ControllerLinkState.Ready);

        Assert.Equal([_time.GetUtcNow()], _wakes);
        Assert.True(first.Disposed);
        Assert.Equal(1, second.FastLinkRequests);
        Assert.Equal(
            [ControllerLinkState.Connecting, ControllerLinkState.Ready, ControllerLinkState.Asleep, ControllerLinkState.Connecting, ControllerLinkState.Ready],
            _states);
    }

    [Fact]
    public async Task Asleep_controller_is_waited_for_without_limit()
    {
        var first = _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        _transport.AdvertiseOnScan.Add(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);
        _transport.AdvertiseOnScan.Clear();

        first.Drop();
        await ScanStartsAsync(2);
        await AdvanceUntilScanStartsAsync(3);

        Assert.Equal(ControllerLinkState.Asleep, _supervisor.State);
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));
        await ReachAsync(ControllerLinkState.Ready);
    }

    [Fact]
    public async Task Idle_controller_is_never_reset()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var connection = _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        _time.Advance(TimeSpan.FromMinutes(5));
        await Task.Delay(20, TestContext.Current.CancellationToken);

        var write = Assert.Single(connection.Writes);
        Assert.Equal(ClickUuids.SyncRx, write.Characteristic);
        Assert.Equal(ClickCommands.HandshakeDefault.Bytes.ToArray(), write.Data);
    }

    [Fact]
    public async Task Unanswered_handshake_shows_handshake_failed()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var connection = _transport.AddConnection(Right);
        connection.HandshakeReply = null;
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await Eventually.TrueAsync(() => connection.Writes.Count == 1, "the handshake is written");

        // The write is seen before the session starts the timer for the reply, so one jump of the clock could miss it.
        await Eventually.TrueAsync(
            () =>
            {
                _time.Advance(TimeSpan.FromSeconds(1));
                return _supervisor.State == ControllerLinkState.HandshakeFailed;
            },
            "the handshake times out");
    }

    [Fact]
    public async Task Clearing_the_target_closes_the_link()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var connection = _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        await _supervisor.SetTargetAsync(null);

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
        Assert.True(connection.Disposed);
        Assert.Null(_supervisor.Target);
        Assert.False(_transport.Scanning);
    }

    [Fact]
    public async Task New_target_closes_the_old_link_first()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AdvertiseOnScan.Add(Other);
        var old = _transport.AddConnection(Right);
        _transport.AddConnection(Other);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        await _supervisor.SetTargetAsync(Other);
        await Eventually.TrueAsync(() => _transport.Log.Contains($"connect {Other:X}"), "the new controller is connected");
        await ReachAsync(ControllerLinkState.Ready);

        var log = _transport.Log.ToList();
        Assert.True(old.Disposed);
        Assert.True(log.IndexOf($"dispose {Right:X}") < log.IndexOf($"connect {Other:X}"));
    }

    [Fact]
    public async Task Target_set_while_waiting_stops_the_old_wait()
    {
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ScanStartsAsync(1);

        await _supervisor.SetTargetAsync(null);

        Assert.False(_transport.Scanning);
        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
    }

    [Theory]
    [InlineData(BluetoothAdapterState.Missing)]
    [InlineData(BluetoothAdapterState.Off)]
    public async Task Unusable_adapter_shows_unavailable_and_does_not_scan(BluetoothAdapterState adapter)
    {
        _adapter.Set(adapter);

        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.Unavailable, _supervisor.State);
        Assert.Equal(adapter, _supervisor.Adapter);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Bluetooth_off_closes_the_link_and_on_reconnects()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var first = _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        var adapterChanges = new ConcurrentQueue<BluetoothAdapterState>();
        _supervisor.AdapterChanged += (_, s) => adapterChanges.Enqueue(s);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        _adapter.Set(BluetoothAdapterState.Off);
        await ReachAsync(ControllerLinkState.Unavailable);
        Assert.True(first.Disposed);
        Assert.False(_transport.Scanning);

        _adapter.Set(BluetoothAdapterState.On);
        await ReachAsync(ControllerLinkState.Ready);
        Assert.Equal([BluetoothAdapterState.Off, BluetoothAdapterState.On], adapterChanges);
    }

    [Fact]
    public async Task No_target_stays_no_controller_while_bluetooth_is_off()
    {
        _adapter.Set(BluetoothAdapterState.Off);

        await _supervisor.StartAsync(null, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
    }

    [Fact]
    public async Task Stop_closes_the_link_and_ignores_later_adapter_changes()
    {
        _transport.AdvertiseOnScan.Add(Right);
        var connection = _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        await _supervisor.StopAsync();
        _adapter.Set(BluetoothAdapterState.Off);
        _adapter.Set(BluetoothAdapterState.On);
        await Task.Delay(20, TestContext.Current.CancellationToken);

        Assert.True(connection.Disposed);
        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
        Assert.Equal(1, ConnectAttempts());
    }

    [Fact]
    public async Task Press_before_a_drop_is_delivered_once_and_the_waking_press_is_not_replayed()
    {
        var first = _transport.AddConnection(Right);
        var second = _transport.AddConnection(Right);
        _transport.AdvertiseOnScan.Add(Right);
        var presses = new ConcurrentQueue<ControllerButtonEvent>();
        _supervisor.Session.ButtonChanged += (_, e) => presses.Enqueue(e);
        await _supervisor.StartAsync(Right, TestContext.Current.CancellationToken);
        await ReachAsync(ControllerLinkState.Ready);

        first.Notify(AllReleased);
        first.Notify(BPressed);
        first.Notify(AllReleased);
        first.Drop();
        await Eventually.TrueAsync(() => _transport.Log.Count(l => l == $"connect {Right:X}") == 2, "it reconnects");
        await ReachAsync(ControllerLinkState.Ready);
        second.Notify(AllReleased);
        second.Notify(AllReleased);

        Assert.Equal(
            [(ButtonEventKind.Press, ButtonAction.ShiftDown), (ButtonEventKind.Release, ButtonAction.ShiftDown)],
            presses.Select(p => (p.Event.Kind, p.Action)));
    }

    [Fact]
    public async Task Waiting_for_the_user_does_not_scan()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);

        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);
        await Task.Delay(20, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.WaitingForConnect, _supervisor.State);
        Assert.True(_supervisor.IsWaitingForUser);
        Assert.Equal(Right, _supervisor.Target);
        Assert.DoesNotContain("scan start", _transport.Log);
        Assert.Equal([ControllerLinkState.WaitingForConnect], _states);
    }

    [Fact]
    public async Task Connect_after_waiting_connects_when_the_controller_advertises()
    {
        _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        await _supervisor.ConnectAsync();
        Assert.Equal(ControllerLinkState.Connecting, _supervisor.State);
        Assert.False(_supervisor.IsWaitingForUser);
        await ScanStartsAsync(1);
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(Right, 0x0A));

        await ReachAsync(ControllerLinkState.Ready);
        Assert.Equal([ControllerLinkState.WaitingForConnect, ControllerLinkState.Connecting, ControllerLinkState.Ready], _states);
    }

    [Fact]
    public async Task After_a_manual_connect_a_drop_reconnects_by_itself()
    {
        var first = _transport.AddConnection(Right);
        _transport.AddConnection(Right);
        _transport.AdvertiseOnScan.Add(Right);
        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);
        await _supervisor.ConnectAsync();
        await ReachAsync(ControllerLinkState.Ready);

        first.Drop();

        await Eventually.TrueAsync(() => _transport.Log.Count(l => l == $"connect {Right:X}") == 2, "it reconnects");
        await ReachAsync(ControllerLinkState.Ready);
    }

    [Fact]
    public async Task Waiting_without_a_target_shows_no_controller()
    {
        await _supervisor.StartAsync(null, waitForUser: true, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
    }

    [Fact]
    public async Task Connect_without_a_target_does_nothing()
    {
        await _supervisor.StartAsync(null, waitForUser: true, TestContext.Current.CancellationToken);

        await _supervisor.ConnectAsync();

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Bluetooth_off_and_on_while_waiting_keeps_waiting()
    {
        _transport.AdvertiseOnScan.Add(Right);
        _transport.AddConnection(Right);
        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        _adapter.Set(BluetoothAdapterState.Off);
        await ReachAsync(ControllerLinkState.Unavailable);
        _adapter.Set(BluetoothAdapterState.On);
        await ReachAsync(ControllerLinkState.WaitingForConnect);
        await Task.Delay(20, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.WaitingForConnect, _supervisor.State);
        Assert.DoesNotContain("scan start", _transport.Log);
    }

    [Fact]
    public async Task Waiting_with_bluetooth_off_shows_unavailable()
    {
        _adapter.Set(BluetoothAdapterState.Off);

        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        Assert.Equal(ControllerLinkState.Unavailable, _supervisor.State);
    }

    [Fact]
    public async Task New_target_while_waiting_connects_at_once()
    {
        _transport.AdvertiseOnScan.Add(Other);
        _transport.AddConnection(Other);
        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        await _supervisor.SetTargetAsync(Other);

        await ReachAsync(ControllerLinkState.Ready);
        Assert.Equal(Other, _supervisor.Target);
        Assert.False(_supervisor.IsWaitingForUser);
    }

    [Fact]
    public async Task Forgetting_while_waiting_shows_no_controller()
    {
        await _supervisor.StartAsync(Right, waitForUser: true, TestContext.Current.CancellationToken);

        await _supervisor.SetTargetAsync(null);

        Assert.Equal(ControllerLinkState.NoController, _supervisor.State);
        Assert.False(_supervisor.IsWaitingForUser);
    }

    private int ConnectAttempts() => _transport.Log.Count(l => l.StartsWith("connect ", StringComparison.Ordinal));

    private Task ReachAsync(ControllerLinkState state) =>
        Eventually.TrueAsync(() => _supervisor.State == state, $"the state is {state} (it is {_supervisor.State})");

    /// <summary>Moves time on a second at a time until the 30 s advertisement wait has ended and a new one started.</summary>
    private Task AdvanceUntilScanStartsAsync(int count) =>
        Eventually.TrueAsync(
            () =>
            {
                _time.Advance(TimeSpan.FromSeconds(1));
                return _transport.Log.Count(l => l == "scan start") >= count;
            },
            $"scanning has started {count} time(s)");

    private Task ScanStartsAsync(int count) =>
        Eventually.TrueAsync(() => _transport.Log.Count(l => l == "scan start") >= count, $"scanning has started {count} time(s)");
}
