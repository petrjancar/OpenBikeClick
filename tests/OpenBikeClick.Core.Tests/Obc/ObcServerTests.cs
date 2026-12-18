using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Obc;

public sealed class ObcServerTests : IAsyncDisposable
{
    private const string DeviceId = "a1b2c3d4e5f6";
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));
    private readonly InMemoryObcListener _listener = new();
    private readonly RecordingAdvertiser _advertiser = new();
    private readonly EventRecorder<string> _warnings = new();
    private readonly EventRecorder<ObcClientChange> _connected = new();
    private readonly EventRecorder<ObcClientChange> _disconnected = new();
    private readonly EventRecorder<ObcAppInfo> _appInfos = new();
    private readonly EventRecorder<ObcButtonSent> _sent = new();
    private readonly EventRecorder<ObcButtonDropped> _dropped = new();
    private readonly EventRecorder<ObcTraffic> _traffic = new();
    private readonly ObcServer _server;

    public ObcServerTests()
    {
        _server = new ObcServer(_listener, _advertiser, new ObcServerOptions { DeviceId = DeviceId }, _time);
        _server.Warning += _warnings.Handler;
        _server.ClientConnected += _connected.Handler;
        _server.ClientDisconnected += _disconnected.Handler;
        _server.AppInfoReceived += _appInfos.Handler;
        _server.ButtonSent += _sent.Handler;
        _server.ButtonDropped += _dropped.Handler;
        _server.Traffic += _traffic.Handler;
    }

    public async ValueTask DisposeAsync() => await _server.DisposeAsync();

    [Fact]
    public async Task Start_listens_on_the_preferred_port_and_advertises_all_txt_records()
    {
        var result = await StartAsync();

        Assert.Equal(ObcServiceInfo.DefaultPreferredPort, _listener.StartedOn);
        Assert.Equal(new ListenResult(47811, 47811, false), result);
        Assert.Equal(47811, _server.Port);
        var advertisement = Assert.Single(_advertiser.Registered);
        Assert.Equal("OpenBikeClick", advertisement.InstanceName);
        Assert.Equal("_openbikecontrol._tcp", advertisement.ServiceType);
        Assert.Equal(47811, advertisement.Port);
        Assert.Equal(
            [
                new("version", "1"),
                new("id", DeviceId),
                new("name", "OpenBikeClick"),
                new("service-uuids", "d273f680-d548-419d-b9d1-fa0472345229"),
                new("manufacturer", "OpenBikeClick"),
                new("model", "Zwift Click V2"),
            ],
            advertisement.TxtRecords);
    }

    [Fact]
    public async Task Taken_preferred_port_is_reported_and_the_actual_port_advertised()
    {
        _listener.OnStart = port => new ListenResult(51234, port, PreferredPortInUse: true);

        await StartAsync();

        Assert.Equal("Port 47811 is in use", await _warnings.NextAsync());
        Assert.Equal(51234, _advertiser.Current!.Port);
        Assert.Equal(51234, _server.Port);
    }

    [Fact]
    public async Task Failed_advertisement_is_reported_and_the_server_still_serves()
    {
        _advertiser.RegisterFailure = new InvalidOperationException("no mDNS");

        await StartAsync();
        var client = await ConnectAsync();

        Assert.Equal("mDNS advertisement failed: no mDNS", await _warnings.NextAsync());
        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Start_twice_is_refused()
    {
        await StartAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _server.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Stop_withdraws_the_advertisement_and_closes_client_and_listener()
    {
        await StartAsync();
        var client = await ConnectAsync();
        await client.NextAsync();

        await _server.StopAsync();

        Assert.Equal(1, _advertiser.Unregistrations);
        Assert.True(_listener.Disposed);
        await client.WhenDisposedAsync();
        Assert.Equal("server stopped", (await _disconnected.NextAsync()).Reason);
        Assert.False(_server.IsClientConnected);
    }

    [Fact]
    public async Task Stop_reports_a_failed_withdrawal()
    {
        _advertiser.UnregisterFailure = new InvalidOperationException("gone");
        await StartAsync();

        await _server.StopAsync();
        await _server.StopAsync();

        Assert.Equal("mDNS withdrawal failed: gone", await _warnings.NextAsync());
        Assert.Equal(1, _advertiser.Unregistrations);
    }

    [Fact]
    public async Task Stop_before_start_does_nothing()
    {
        await _server.StopAsync();

        Assert.Equal(0, _advertiser.Unregistrations);
    }

    [Fact]
    public async Task Client_gets_device_status_first()
    {
        await StartAsync();
        _server.SetControllerStatus(90, connected: true);

        var client = await ConnectAsync();

        Assert.Equal("02 5A 01", Hex(await client.NextAsync()));
        Assert.Equal("192.168.1.1:5000", (await _connected.NextAsync()).RemoteEndPoint);
        Assert.True(_server.IsClientConnected);
    }

    [Theory]
    [InlineData(ObcButtons.ShiftUp, "01 01 01", "01 01 00")]
    [InlineData(ObcButtons.ShiftDown, "01 02 01", "01 02 00")]
    public async Task Press_and_release_are_sent_as_one_button_messages(byte button, string press, string release)
    {
        var client = await StartedWithClientAsync();

        _server.SendButton(button, pressed: true, _time.GetTimestamp());
        _server.SendButton(button, pressed: false, _time.GetTimestamp());

        Assert.Equal(press, Hex(await client.NextAsync()));
        Assert.Equal(release, Hex(await client.NextAsync()));
        Assert.Equal(new ObcButtonSent(button, true, TimeSpan.Zero), await _sent.NextAsync());
        Assert.Equal(new ObcButtonSent(button, false, TimeSpan.Zero), await _sent.NextAsync());
    }

    [Fact]
    public async Task Latency_runs_from_the_notification_timestamp()
    {
        var client = await StartedWithClientAsync();
        var threeMillisecondsAgo = _time.GetTimestamp() - (_time.TimestampFrequency * 3 / 1000);

        _server.SendButton(ObcButtons.ShiftUp, pressed: true, threeMillisecondsAgo);
        await client.NextAsync();

        Assert.Equal(TimeSpan.FromMilliseconds(3), (await _sent.NextAsync()).Latency);
    }

    [Fact]
    public async Task Presses_without_a_client_are_dropped_and_not_sent_later()
    {
        await StartAsync();

        _server.SendButton(ObcButtons.ShiftDown, pressed: true, _time.GetTimestamp());
        _server.SendButton(ObcButtons.ShiftDown, pressed: false, _time.GetTimestamp());
        Assert.Equal(new ObcButtonDropped(ObcButtons.ShiftDown, true, "no client connected"), await _dropped.NextAsync());
        Assert.Equal(new ObcButtonDropped(ObcButtons.ShiftDown, false, "no client connected"), await _dropped.NextAsync());

        var client = await ConnectAsync();
        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());

        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Release_of_a_press_the_client_never_got_is_dropped()
    {
        await StartAsync();
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());
        await _dropped.NextAsync();
        var client = await ConnectAsync();
        await client.NextAsync();

        _server.SendButton(ObcButtons.ShiftUp, pressed: false, _time.GetTimestamp());
        _server.SendButton(ObcButtons.ShiftDown, pressed: true, _time.GetTimestamp());

        Assert.Equal(new ObcButtonDropped(ObcButtons.ShiftUp, false, "the client did not receive the press"), await _dropped.NextAsync());
        Assert.Equal("01 02 01", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task New_client_replaces_the_old_one()
    {
        var first = await StartedWithClientAsync();
        await _connected.NextAsync();

        var second = await ConnectAsync();
        await second.NextAsync();
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());

        await first.WhenDisposedAsync();
        Assert.Equal(new ObcClientChange("192.168.1.1:5000", "replaced by a new client"), await _disconnected.NextAsync());
        Assert.Equal("192.168.1.2:5000", (await _connected.NextAsync()).RemoteEndPoint);
        Assert.Equal("01 01 01", Hex(await second.NextAsync()));
        Assert.False(first.TryNext(out _));
    }

    [Fact]
    public async Task Replaced_client_keeps_no_held_buttons()
    {
        var first = await StartedWithClientAsync();
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());
        await first.NextAsync();

        var second = await ConnectAsync();
        await second.NextAsync();
        _server.SendButton(ObcButtons.ShiftUp, pressed: false, _time.GetTimestamp());

        Assert.Equal("the client did not receive the press", (await _dropped.NextAsync()).Reason);
    }

    [Fact]
    public async Task Client_closing_the_connection_is_reported_and_the_next_one_accepted()
    {
        var client = await StartedWithClientAsync();

        client.Close();

        Assert.Equal("closed by the client", (await _disconnected.NextAsync()).Reason);
        Assert.False(_server.IsClientConnected);
        var next = await ConnectAsync();
        Assert.Equal("02 FF 00", Hex(await next.NextAsync()));
    }

    [Fact]
    public async Task Failed_read_is_reported_as_gone()
    {
        var client = await StartedWithClientAsync();

        client.FailRead(new IOException("reset"));

        Assert.Equal("read failed: reset", (await _disconnected.NextAsync()).Reason);
    }

    [Fact]
    public async Task Failed_write_drops_the_client_and_the_press()
    {
        var client = await StartedWithClientAsync();
        client.WriteFailure = new IOException("broken pipe");

        _server.SendButton(ObcButtons.ShiftDown, pressed: true, _time.GetTimestamp());

        Assert.Equal("write failed: broken pipe", (await _disconnected.NextAsync()).Reason);
        Assert.Equal("write to the client failed", (await _dropped.NextAsync()).Reason);
        Assert.False(_server.IsClientConnected);
        await client.WhenDisposedAsync();
    }

    [Fact]
    public async Task Stalled_write_times_out_and_drops_the_client()
    {
        var client = await StartedWithClientAsync();
        client.StallWrites = true;

        _server.SendButton(ObcButtons.ShiftDown, pressed: true, _time.GetTimestamp());
        await client.WhenWriteStalledAsync();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal("write timed out", (await _disconnected.NextAsync()).Reason);
    }

    [Fact]
    public async Task App_info_with_shift_and_steering_buttons_is_kept_without_warning()
    {
        var client = await StartedWithClientAsync();
        var info = new ObcAppInfo("mywhoosh", "5.1.0", [0x01, 0x02, 0x10, 0x18, 0x19]);

        client.Send(ObcMessages.AppInfo(info));

        Assert.Equal(info, await _appInfos.NextAsync());
        Assert.Equal(info, _server.ClientAppInfo);
        Assert.False(_warnings.TryNext(out _));
    }

    [Fact]
    public async Task App_info_without_shift_buttons_warns()
    {
        var client = await StartedWithClientAsync();

        client.Send(ObcMessages.AppInfo(new ObcAppInfo("mywhoosh", "5.1.0", [0x10, 0x14, 0x18, 0x19])));

        Assert.Equal(ObcServer.NoShiftSupportWarning, await _warnings.NextAsync());
        Assert.False(_warnings.TryNext(out _));
    }

    [Fact]
    public async Task App_info_without_steering_buttons_warns()
    {
        var client = await StartedWithClientAsync();

        client.Send(ObcMessages.AppInfo(new ObcAppInfo("mywhoosh", "5.1.0", [0x01, 0x02, 0x18])));

        Assert.Equal(ObcServer.NoSteeringSupportWarning, await _warnings.NextAsync());
        Assert.False(_warnings.TryNext(out _));
    }

    [Fact]
    public async Task App_info_without_shift_and_steering_buttons_warns_twice_shifting_first()
    {
        var client = await StartedWithClientAsync();

        client.Send(ObcMessages.AppInfo(new ObcAppInfo("mywhoosh", "5.1.0", [0x10, 0x14])));

        Assert.Equal(ObcServer.NoShiftSupportWarning, await _warnings.NextAsync());
        Assert.Equal(ObcServer.NoSteeringSupportWarning, await _warnings.NextAsync());
    }

    [Fact]
    public async Task App_info_without_a_button_list_gives_no_warning()
    {
        var client = await StartedWithClientAsync();
        var info = new ObcAppInfo("mywhoosh", "5.1.0", []);

        client.Send(ObcMessages.AppInfo(info));

        Assert.Equal(info, await _appInfos.NextAsync());
        Assert.False(_warnings.TryNext(out _));
    }

    [Fact]
    public async Task App_info_belongs_to_its_connection()
    {
        var first = await StartedWithClientAsync();
        first.Send(ObcMessages.AppInfo(new ObcAppInfo("mywhoosh", "5.1.0", [])));
        await _appInfos.NextAsync();

        first.Close();
        await _disconnected.NextAsync();
        var second = await ConnectAsync();
        await second.NextAsync();

        Assert.Null(_server.ClientAppInfo);
    }

    [Fact]
    public async Task Client_without_app_info_still_gets_shifts()
    {
        var client = await StartedWithClientAsync();

        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());

        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
        Assert.Null(_server.ClientAppInfo);
        Assert.False(_warnings.TryNext(out _));
    }

    [Fact]
    public async Task Haptic_requests_get_no_answer_and_the_connection_stays()
    {
        var client = await StartedWithClientAsync();

        client.Send([0x03, 0x01, 0x00, 0x00]);
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());

        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
        Assert.True(_server.IsClientConnected);
    }

    [Fact]
    public async Task Unknown_bytes_are_logged_as_hex_and_app_info_still_read()
    {
        var client = await StartedWithClientAsync();
        var info = new ObcAppInfo("app", "1", []);

        client.Send([0x7F, 0x01]);
        var warning = await _warnings.NextAsync();
        client.Send(ObcMessages.AppInfo(info));

        Assert.Equal("Unreadable client message (unknown message type 0x7F): 7F01", warning);
        Assert.Equal(info, await _appInfos.NextAsync());
        Assert.True(_server.IsClientConnected);
    }

    [Fact]
    public async Task Keep_alive_is_not_a_warning()
    {
        // Regression (9.5): MyWhoosh 5.7.0 sends a single 00 byte every 4 s, and each one was logged as a warning.
        var client = await StartedWithClientAsync();
        var info = new ObcAppInfo("mywhoosh", "5.7.0", [ObcButtons.ShiftUp, ObcButtons.ShiftDown, ObcButtons.SteerLeft, ObcButtons.SteerRight]);

        client.Send([0x00]);
        client.Send([0x00]);
        client.Send(ObcMessages.AppInfo(info));

        Assert.Equal(info, await _appInfos.NextAsync());
        Assert.False(_warnings.TryNext(out var warning), $"no warning, but got: {warning}");
        Assert.True(_server.IsClientConnected);
    }

    [Fact]
    public async Task Status_change_is_sent_once()
    {
        var client = await StartedWithClientAsync();

        _server.SetControllerStatus(90, connected: true);
        _server.SetControllerStatus(90, connected: true);
        _server.SetControllerStatus(90, connected: false);
        _server.SetControllerStatus(null, connected: false);

        Assert.Equal("02 5A 01", Hex(await client.NextAsync()));
        Assert.Equal("02 5A 00", Hex(await client.NextAsync()));
        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());
        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Status_is_repeated_every_30_seconds()
    {
        var client = await StartedWithClientAsync();
        _server.SetControllerStatus(80, connected: true);
        Assert.Equal("02 50 01", Hex(await client.NextAsync()));

        _time.Advance(TimeSpan.FromSeconds(29));
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());
        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal("02 50 01", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Status_tick_without_a_client_sends_nothing()
    {
        await StartAsync();

        _time.Advance(TimeSpan.FromSeconds(30));
        var client = await ConnectAsync();

        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());
        Assert.Equal("01 01 01", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Hundred_rapid_presses_arrive_in_order_once_each()
    {
        var client = await StartedWithClientAsync();

        for (var i = 0; i < 100; i++)
        {
            _server.SendButton(ObcButtons.ShiftDown, pressed: true, _time.GetTimestamp());
            _server.SendButton(ObcButtons.ShiftDown, pressed: false, _time.GetTimestamp());
        }

        for (var i = 0; i < 100; i++)
        {
            Assert.Equal("01 02 01", Hex(await client.NextAsync()));
            Assert.Equal("01 02 00", Hex(await client.NextAsync()));
        }

        Assert.False(client.TryNext(out _));
    }

    [Fact]
    public async Task Buttons_after_stop_are_dropped()
    {
        await StartAsync();
        await _server.StopAsync();

        _server.SendButton(ObcButtons.ShiftUp, pressed: true, _time.GetTimestamp());

        Assert.Equal("server is not running", (await _dropped.NextAsync()).Reason);
    }

    [Fact]
    public async Task Transient_accept_failure_is_reported_and_accepting_continues()
    {
        _listener.NextAcceptFailure = new InvalidOperationException("too many files");
        await StartAsync();

        Assert.Equal("Accepting a client failed: too many files", await _warnings.NextAsync());
        var client = await ConnectAsync();
        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
    }

    [Fact]
    public async Task Traffic_is_reported_both_ways()
    {
        var client = await StartedWithClientAsync();

        client.Send([0x03, 0x01, 0x00, 0x00]);

        var outgoing = await _traffic.NextAsync();
        var incoming = await _traffic.NextAsync();
        Assert.True(outgoing.Outgoing);
        Assert.Equal("02 FF 00", Hex(outgoing.Data));
        Assert.False(incoming.Outgoing);
        Assert.Equal("03 01 00 00", Hex(incoming.Data));
    }

    private static string Hex(byte[] data) => Convert.ToHexString(data).Chunk(2).Select(c => new string(c)).Aggregate((a, b) => a + " " + b);

    private Task<ListenResult> StartAsync() => _server.StartAsync(TestContext.Current.CancellationToken);

    private async Task<FakeObcConnection> ConnectAsync()
    {
        var client = _listener.Connect();
        await Task.Yield();
        return client;
    }

    private async Task<FakeObcConnection> StartedWithClientAsync()
    {
        await StartAsync();
        var client = await ConnectAsync();
        Assert.Equal("02 FF 00", Hex(await client.NextAsync()));
        return client;
    }
}
