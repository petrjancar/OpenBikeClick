using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Controllers;

public sealed class ControllerSessionTests : IAsyncDisposable
{
    private static readonly byte[] AllReleased = Hex.Parse("23 08 FF FF FF FF 0F");
    private static readonly byte[] YPressed = Hex.Parse("23 08 BF FF FF FF 0F");
    private static readonly byte[] BPressed = Hex.Parse("23 08 DF FF FF FF 0F");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport _transport = new();
    private readonly List<ControllerButtonEvent> _buttons = [];
    private readonly List<RawTrafficRecord> _raw = [];
    private readonly List<ReceivedMessage> _messages = [];
    private readonly List<DateTimeOffset> _disconnects = [];
    private ControllerSession? _session;

    public ControllerSessionTests()
    {
        _transport.AdvertiseOnScan.Add(FakeTransport.RightClick);
        _transport.AdvertiseOnScan.Add(FakeTransport.LeftClick);
    }

    public async ValueTask DisposeAsync()
    {
        if (_session is not null)
        {
            await _session.DisposeAsync();
        }
    }

    [Fact]
    public async Task Connect_subscribes_and_completes_the_handshake()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.True(result.IsConnected);
        Assert.Equal(FakeConnection.RideOnReply, result.ReceivedBytes);
        Assert.Equal(ControllerSessionState.Ready, session.State);
        Assert.Equal([ClickUuids.Async, ClickUuids.SyncTx], connection.Subscriptions);
        var write = Assert.Single(connection.Writes);
        Assert.Equal(ClickUuids.SyncRx, write.Characteristic);
        Assert.Equal(Hex.Parse("52 69 64 65 4F 6E 02 03"), write.Data);
        Assert.False(_transport.Scanning);
    }

    [Fact]
    public async Task State_changes_are_reported_in_order()
    {
        _transport.AddConnection(FakeTransport.RightClick);
        var session = CreateSession();
        var states = new List<ControllerSessionState>();
        session.StateChanged += (_, s) => states.Add(s);

        await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(
            [ControllerSessionState.WaitingForAdvertisement, ControllerSessionState.Connecting, ControllerSessionState.Handshaking, ControllerSessionState.Ready],
            states);
    }

    [Fact]
    public async Task Button_press_after_the_handshake_gives_a_shift_event()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync();

        connection.Notify(AllReleased);
        _time.Advance(TimeSpan.FromSeconds(1));
        connection.Notify(YPressed);
        connection.Notify(YPressed);
        connection.Notify(AllReleased);
        connection.Notify(BPressed);

        Assert.Equal(
            [
                new ControllerButtonEvent(new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Press, _time.GetUtcNow()), ButtonAction.ShiftUp, _time.GetTimestamp()),
                new ControllerButtonEvent(new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Release, _time.GetUtcNow()), ButtonAction.ShiftUp, _time.GetTimestamp()),
                new ControllerButtonEvent(new ButtonEvent(ClickV2Buttons.B, ButtonEventKind.Press, _time.GetUtcNow()), ButtonAction.ShiftDown, _time.GetTimestamp()),
            ],
            _buttons);
        Assert.Equal(_time.GetUtcNow(), session.LastButtonMessageAt);
    }

    [Fact]
    public async Task Button_events_carry_the_notification_timestamp()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        await ConnectedSessionAsync();
        var first = _time.GetTimestamp();

        connection.Notify(YPressed);
        _time.Advance(TimeSpan.FromMilliseconds(250));
        connection.Notify(AllReleased);

        Assert.Equal(first, _buttons[0].ReceivedTimestamp);
        Assert.Equal(TimeSpan.FromMilliseconds(250), _time.GetElapsedTime(first, _buttons[1].ReceivedTimestamp));
    }

    [Fact]
    public async Task Handshake_without_reply_fails_after_five_seconds_and_reports_received_bytes()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.HandshakeReply = Hex.Parse("FF 03 01 02");
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(4.9));
        Assert.False(connecting.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(0.1));
        var result = await connecting;

        Assert.Equal(ConnectOutcome.HandshakeFailed, result.Outcome);
        Assert.Equal("Controller handshake failed", result.Message);
        Assert.Equal(Hex.Parse("FF 03 01 02"), result.ReceivedBytes);
        Assert.Equal(ControllerSessionState.HandshakeFailed, session.State);
    }

    [Fact]
    public async Task After_a_failed_handshake_messages_are_still_decoded()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.HandshakeReply = null;
        var session = CreateSession();
        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(5));
        var result = await connecting;

        connection.Notify(AllReleased);
        connection.Notify(YPressed);

        Assert.Empty(result.ReceivedBytes);
        Assert.Equal(ButtonAction.ShiftUp, Assert.Single(_buttons).Action);
    }

    [Fact]
    public async Task Controller_that_does_not_advertise_is_not_found()
    {
        _transport.AdvertiseOnScan.Clear();
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(30));
        var result = await connecting;

        Assert.Equal(new ConnectResult(ConnectOutcome.NotFound, "Controller not found; press a button on it to wake it", []).Outcome, result.Outcome);
        Assert.Equal(ControllerSession.NotFoundMessage, result.Message);
        Assert.False(result.IsConnected);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
        Assert.False(_transport.Scanning);
        Assert.DoesNotContain(_transport.Log, entry => entry.StartsWith("connect", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Connect_waits_for_a_fresh_advertisement_of_that_address()
    {
        _transport.AdvertiseOnScan.Clear();
        _transport.AddConnection(FakeTransport.RightClick);
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.LeftClick, 0x0B));
        Assert.Equal(ControllerSessionState.WaitingForAdvertisement, session.State);
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A));
        var result = await connecting;

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.Equal(
            new RawTrafficRecord(_time.GetUtcNow(), RawDirection.Advertisement, "C1:00:00:00:00:01", [0x4A, 0x09, 0x0A, 0x11, 0x22]),
            _raw[0]);
    }

    [Fact]
    public async Task Connection_failure_gives_the_other_app_hint()
    {
        _transport.ConnectThrows = true;
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Equal("Could not connect; make sure the controller is not paired in another app", result.Message);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
    }

    [Fact]
    public async Task Missing_zwift_characteristics_are_retried_once_then_fail_with_the_hint()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        IReadOnlyList<GattServiceInfo> partial = [FakeConnection.ClickV2Services[1]];
        connection.Discoveries.Clear();
        connection.Discoveries.Enqueue(partial);
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Equal(ControllerSession.ConnectFailedMessage, result.Message);
        Assert.Equal(2, _transport.Log.Count(entry => entry.StartsWith("discover", StringComparison.Ordinal)));
        Assert.Equal(partial, session.Services);
        Assert.True(connection.Disposed);
        Assert.Empty(connection.Writes);
    }

    [Fact]
    public async Task Partial_first_discovery_succeeds_on_the_retry()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.Discoveries.Clear();
        connection.Discoveries.Enqueue([FakeConnection.ClickV2Services[1]]);
        connection.Discoveries.Enqueue(FakeConnection.ClickV2Services);
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.Equal(FakeConnection.ClickV2Services, session.Services);
    }

    [Fact]
    public async Task Subscribe_failure_gives_the_other_app_hint()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.SubscribeThrows = true;
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task Battery_level_and_firmware_revision_are_read()
    {
        _transport.AddConnection(FakeTransport.RightClick);

        var session = await ConnectedSessionAsync();

        Assert.Equal(80, session.BatteryPercent);
        Assert.Equal("1.2.0", session.FirmwareRevision);
    }

    [Fact]
    public async Task Battery_level_is_unknown_without_a_battery_service()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.Discoveries.Clear();
        connection.Discoveries.Enqueue([FakeConnection.ClickV2Services[0]]);

        var session = await ConnectedSessionAsync();

        Assert.Null(session.BatteryPercent);
        Assert.Null(session.FirmwareRevision);
    }

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 101 })]
    [InlineData(new byte[] { 50, 1 })]
    public async Task Battery_level_is_unknown_when_the_value_is_invalid(byte[] value)
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.Values[ClickUuids.BatteryLevel] = value;

        var session = await ConnectedSessionAsync();

        Assert.Null(session.BatteryPercent);
    }

    [Fact]
    public async Task Battery_level_is_unknown_when_reading_fails()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.Values.Clear();

        var session = await ConnectedSessionAsync();

        Assert.Null(session.BatteryPercent);
        Assert.Null(session.FirmwareRevision);
    }

    [Fact]
    public async Task Battery_message_updates_the_level()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync();
        var reported = new List<int>();
        session.BatteryChanged += (_, percent) => reported.Add(percent);

        connection.Notify(Hex.Parse("19 10 4B"));

        Assert.Equal([75], reported);
        Assert.Equal(75, session.BatteryPercent);
    }

    [Fact]
    public async Task Link_drop_is_reported_with_its_time()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync();
        _time.Advance(TimeSpan.FromSeconds(61));

        connection.Drop();

        Assert.Equal([_time.GetUtcNow()], _disconnects);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
        Assert.Equal(new RawTrafficRecord(_time.GetUtcNow(), RawDirection.Disconnect, string.Empty, []), _raw[^1]);
        Assert.True(connection.Disposed);

        connection.Notify(AllReleased);
        connection.Notify(YPressed);
        Assert.Empty(_buttons);
    }

    [Fact]
    public async Task Failed_write_during_the_handshake_is_a_link_drop()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.WriteThrows = true;
        var session = CreateSession();

        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Single(_disconnects);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
    }

    [Fact]
    public async Task Link_drop_during_the_handshake_fails_the_connect()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.HandshakeReply = null;
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        connection.Drop();
        var result = await connecting;

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Single(_disconnects);
    }

    [Fact]
    public async Task Link_drop_while_a_setup_call_hangs_fails_the_connect()
    {
        // Regression (9.3): after Windows resumed, the link dropped during service discovery, the WinRT call never
        // returned, and the connect never finished, so the controller was never reconnected.
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.DiscoveryGate = new TaskCompletionSource<IReadOnlyList<GattServiceInfo>>();
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        await connection.DiscoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        connection.Drop();
        var result = await connecting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
        Assert.Single(_disconnects);
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task Setup_that_never_finishes_fails_after_the_setup_timeout()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.DiscoveryGate = new TaskCompletionSource<IReadOnlyList<GattServiceInfo>>();
        var session = CreateSession();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        await connection.DiscoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(14));
        Assert.False(connecting.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        var result = await connecting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.ConnectFailed, result.Outcome);
        Assert.Empty(_disconnects);
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task Cancel_while_a_setup_call_hangs_ends_the_connect()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.DiscoveryGate = new TaskCompletionSource<IReadOnlyList<GattServiceInfo>>();
        var session = CreateSession();
        using var cancel = new CancellationTokenSource();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, cancel.Token);
        await connection.DiscoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connecting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task Late_end_of_an_abandoned_setup_does_not_change_the_state()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var gate = new TaskCompletionSource<IReadOnlyList<GattServiceInfo>>();
        connection.DiscoveryGate = gate;
        var session = CreateSession();
        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        await connection.DiscoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        connection.Drop();
        await connecting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        var states = new List<ControllerSessionState>();
        session.StateChanged += (_, s) => states.Add(s);

        gate.SetResult(FakeConnection.ClickV2Services);
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.Empty(states);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
    }

    [Fact]
    public async Task Connecting_another_controller_disconnects_the_first_one_first()
    {
        var first = _transport.AddConnection(FakeTransport.RightClick);
        _transport.AddConnection(FakeTransport.LeftClick);
        var session = await ConnectedSessionAsync();

        var result = await session.ConnectAsync(FakeTransport.LeftClick, TestContext.Current.CancellationToken);

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.True(first.Disposed);
        var log = _transport.Log;
        Assert.True(log.IndexOf($"dispose {FakeTransport.RightClick:X}") < log.IndexOf($"connect {FakeTransport.LeftClick:X}"));
        Assert.Empty(_disconnects);

        first.Notify(AllReleased);
        first.Notify(YPressed);
        Assert.Empty(_buttons);
    }

    [Fact]
    public async Task Disconnect_closes_without_reporting_a_drop()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync();

        await session.DisconnectAsync();
        await session.DisconnectAsync();
        connection.Drop();

        Assert.True(connection.Disposed);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
        Assert.Empty(_disconnects);
    }

    [Fact]
    public async Task Writes_go_only_to_sync_rx_even_with_a_firmware_update_service()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = CreateSession(new ControllerSessionOptions { Handshake = HandshakeVariant.Extended, ResetAfterIdle = TimeSpan.FromSeconds(50) });

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromMilliseconds(100));
        _time.Advance(TimeSpan.FromMilliseconds(100));
        await connecting;
        _time.Advance(TimeSpan.FromSeconds(50));

        Assert.Contains(session.Services, s => s.Uuid == FakeConnection.FirmwareUpdateService);
        Assert.Equal(4, connection.Writes.Count);
        Assert.All(connection.Writes, write => Assert.Equal(ClickUuids.SyncRx, write.Characteristic));
    }

    [Fact]
    public async Task Plain_handshake_writes_ride_on_alone()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);

        await ConnectedSessionAsync(new ControllerSessionOptions { Handshake = HandshakeVariant.Plain });

        Assert.Equal("RideOn"u8.ToArray(), Assert.Single(connection.Writes).Data);
    }

    [Fact]
    public async Task Extended_handshake_writes_three_commands_100_ms_apart()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = CreateSession(new ControllerSessionOptions { Handshake = HandshakeVariant.Extended });

        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        Assert.Single(connection.Writes);
        _time.Advance(TimeSpan.FromMilliseconds(99));
        Assert.Single(connection.Writes);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(2, connection.Writes.Count);
        _time.Advance(TimeSpan.FromMilliseconds(100));
        var result = await connecting;

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.Equal([Hex.Parse("00 08 00"), Hex.Parse("00 08 10")], connection.Writes.Skip(1).Select(w => w.Data));
    }

    [Fact]
    public async Task Idle_reset_is_written_after_the_idle_time_without_button_messages()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync(new ControllerSessionOptions { ResetAfterIdle = TimeSpan.FromSeconds(50) });
        var resets = new List<DateTimeOffset>();
        session.IdleResetSent += (_, time) => resets.Add(time);

        _time.Advance(TimeSpan.FromSeconds(40));
        connection.Notify(AllReleased);
        _time.Advance(TimeSpan.FromSeconds(49));
        Assert.Single(connection.Writes);

        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal([0x18], connection.Writes[^1].Data);
        Assert.Equal([_time.GetUtcNow()], resets);
    }

    [Fact]
    public async Task Without_the_option_no_idle_reset_is_written()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        await ConnectedSessionAsync();

        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Single(connection.Writes);
    }

    [Fact]
    public async Task Failed_idle_reset_is_a_link_drop()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync(new ControllerSessionOptions { ResetAfterIdle = TimeSpan.FromSeconds(50) });
        var resets = 0;
        session.IdleResetSent += (_, _) => resets++;
        connection.WriteThrows = true;

        _time.Advance(TimeSpan.FromSeconds(50));

        Assert.Equal(0, resets);
        Assert.Single(_disconnects);
    }

    [Fact]
    public async Task Raw_traffic_covers_reads_writes_indications_and_notifications()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        await ConnectedSessionAsync();

        connection.Notify(YPressed);
        connection.NotifyOn(ClickUuids.BatteryLevel, 0x50);

        var now = _time.GetUtcNow();
        Assert.Equal(
            [
                new RawTrafficRecord(now, RawDirection.Advertisement, "C1:00:00:00:00:01", [0x4A, 0x09, 0x0A, 0x11, 0x22]),
                new RawTrafficRecord(now, RawDirection.Read, ClickUuids.BatteryLevel.ToString(), [80]),
                new RawTrafficRecord(now, RawDirection.Read, ClickUuids.FirmwareRevision.ToString(), "1.2.0\0"u8.ToArray()),
                new RawTrafficRecord(now, RawDirection.Write, ClickUuids.SyncRx.ToString(), Hex.Parse("52 69 64 65 4F 6E 02 03")),
                new RawTrafficRecord(now, RawDirection.Indication, ClickUuids.SyncTx.ToString(), FakeConnection.RideOnReply),
                new RawTrafficRecord(now, RawDirection.Notification, ClickUuids.Async.ToString(), YPressed),
                new RawTrafficRecord(now, RawDirection.Notification, ClickUuids.BatteryLevel.ToString(), [0x50]),
            ],
            _raw);
    }

    [Fact]
    public async Task Malformed_message_is_reported_and_later_messages_still_decode()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        await ConnectedSessionAsync();

        connection.Notify(AllReleased);
        connection.Notify(0x23, 0x08, 0xBF);
        connection.Notify(YPressed);

        Assert.Equal(new MalformedMessage("button message payload is not valid protobuf"), _messages[1].Message);
        Assert.Equal([0x23, 0x08, 0xBF], _messages[1].Data);
        Assert.Equal(ButtonAction.ShiftUp, Assert.Single(_buttons).Action);
    }

    [Fact]
    public async Task First_press_after_connect_is_not_lost()
    {
        // Regression (task 5.2 capture): after connecting, the first message the controller sent was
        // already "Y pressed"; it was taken as a baseline and only "Y released" was reported.
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        await ConnectedSessionAsync();

        connection.Notify(YPressed);
        connection.Notify(AllReleased);

        Assert.Equal(
            [(ClickV2Buttons.Y, ButtonEventKind.Press, ButtonAction.ShiftUp), (ClickV2Buttons.Y, ButtonEventKind.Release, ButtonAction.ShiftUp)],
            _buttons.Select(b => (b.Event.Button, b.Event.Kind, b.Action)));
    }

    [Fact]
    public async Task First_press_after_a_reconnect_is_not_lost()
    {
        // Regression (task 5.2 capture): the press after the controller woke from its idle drop was lost.
        var first = _transport.AddConnection(FakeTransport.RightClick);
        var second = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync();
        first.Notify(YPressed);
        first.Notify(AllReleased);
        first.Drop();

        await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        second.Notify(YPressed);

        Assert.Equal(2, _buttons.Count(b => b.Event.Kind == ButtonEventKind.Press));
    }

    [Fact]
    public async Task Cancelled_connect_stops_scanning_and_closes()
    {
        _transport.AdvertiseOnScan.Clear();
        var session = CreateSession();
        using var cancellation = new CancellationTokenSource();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connecting);
        Assert.False(_transport.Scanning);
    }

    [Fact]
    public async Task Cancelled_handshake_closes_the_connection()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.HandshakeReply = null;
        var session = CreateSession();
        using var cancellation = new CancellationTokenSource();

        var connecting = session.ConnectAsync(FakeTransport.RightClick, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connecting);
        Assert.True(connection.Disposed);
        Assert.Equal(ControllerSessionState.Disconnected, session.State);
    }

    [Fact]
    public async Task Fast_link_is_not_requested_by_default()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);

        var session = await ConnectedSessionAsync();

        Assert.Equal(0, connection.FastLinkRequests);
        Assert.Null(session.FastLinkGranted);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, false)]
    public async Task Fast_link_option_requests_a_faster_connection_once(bool? osAnswer, bool granted)
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        connection.FastLinkResult = osAnswer;

        var session = await ConnectedSessionAsync(new ControllerSessionOptions { FastLink = true });

        Assert.Equal(1, connection.FastLinkRequests);
        Assert.Equal(granted, session.FastLinkGranted);
        Assert.Equal(ControllerSessionState.Ready, session.State);
    }

    [Fact]
    public async Task Connection_interval_and_its_changes_are_reported_while_connected()
    {
        var connection = _transport.AddConnection(FakeTransport.RightClick);
        var session = await ConnectedSessionAsync(new ControllerSessionOptions { FastLink = true });
        var changes = new List<TimeSpan>();
        session.ConnectionIntervalChanged += (_, interval) => changes.Add(interval);

        Assert.Equal(TimeSpan.FromMilliseconds(45), session.ConnectionInterval);
        connection.ChangeInterval(TimeSpan.FromMilliseconds(15));
        Assert.Equal(TimeSpan.FromMilliseconds(15), session.ConnectionInterval);

        connection.Drop();
        connection.ChangeInterval(TimeSpan.FromMilliseconds(30));

        Assert.Equal([TimeSpan.FromMilliseconds(15)], changes);
        Assert.Null(session.ConnectionInterval);
    }

    [Fact]
    public async Task Interval_changes_of_a_replaced_connection_are_ignored()
    {
        var first = _transport.AddConnection(FakeTransport.RightClick);
        _transport.AddConnection(FakeTransport.LeftClick);
        var session = await ConnectedSessionAsync();
        var changes = 0;
        session.ConnectionIntervalChanged += (_, _) => changes++;

        await session.ConnectAsync(FakeTransport.LeftClick, TestContext.Current.CancellationToken);
        first.ChangeInterval(TimeSpan.FromMilliseconds(15));

        Assert.Equal(0, changes);
    }

    private ControllerSession CreateSession(ControllerSessionOptions? options = null)
    {
        _session = new ControllerSession(_transport, _time, options);
        _session.ButtonChanged += (_, e) => _buttons.Add(e);
        _session.RawTraffic += (_, r) => _raw.Add(r);
        _session.MessageReceived += (_, m) => _messages.Add(m);
        _session.Disconnected += (_, t) => _disconnects.Add(t);
        return _session;
    }

    private async Task<ControllerSession> ConnectedSessionAsync(ControllerSessionOptions? options = null)
    {
        var session = CreateSession(options);
        var result = await session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        return session;
    }
}
