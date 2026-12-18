using Microsoft.Extensions.Logging;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Tests.TestSupport;
using ButtonEvent = OpenBikeClick.Core.Input.ButtonEvent;

namespace OpenBikeClick.Core.Tests.Logging;

public sealed class ActivityLogTests
{
    private const ulong Address = 0xF4C4593F0994;
    private static readonly DateTimeOffset At = new(2026, 12, 11, 18, 42, 31, TimeSpan.Zero);

    private readonly RecordingLogger _logger = new();
    private readonly ActivityLog _log;
    private readonly List<ActivityEntry> _entries = [];

    public ActivityLogTests()
    {
        _log = new ActivityLog(_logger);
        _log.EntryAdded += (_, entry) => _entries.Add(entry);
    }

    [Fact]
    public void Shift_sent_row_names_the_controller_button_and_the_latency()
    {
        _log.Handle(Button(ClickV2Buttons.Y, ButtonEventKind.Press, ButtonAction.ShiftUp));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.ShiftUp, true, TimeSpan.FromMicroseconds(1150))));
        _log.Handle(Button(ClickV2Buttons.Y, ButtonEventKind.Release, ButtonAction.ShiftUp));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.ShiftUp, false, TimeSpan.FromMicroseconds(480))));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Sent, "Y pressed → shift up", "Sent", "1.2 ms"),
                new ActivityEntry(At, ActivityKind.Sent, "Y released → shift up", "Sent", "0.5 ms"),
            ],
            _entries);
        Assert.Equal((LogLevel.Information, "Y pressed → shift up | Sent | 1.2 ms"), _logger.Entries[0]);
    }

    [Fact]
    public void Steering_rows_name_the_controller_button_and_the_latency()
    {
        _log.Handle(Button(ClickV2Buttons.Z, ButtonEventKind.Press, ButtonAction.SteerLeft));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.SteerLeft, true, TimeSpan.FromMicroseconds(400))));
        _log.Handle(Button(ClickV2Buttons.A, ButtonEventKind.Release, ButtonAction.SteerRight));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.SteerRight, false, TimeSpan.FromMicroseconds(500))));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Sent, "Z pressed → steer left", "Sent", "0.4 ms"),
                new ActivityEntry(At, ActivityKind.Sent, "A released → steer right", "Sent", "0.5 ms"),
            ],
            _entries);
    }

    [Fact]
    public void Dropped_steering_reads_mywhoosh_not_connected()
    {
        _log.Handle(Button(ClickV2Buttons.A, ButtonEventKind.Press, ButtonAction.SteerRight));
        _log.Handle(new ButtonDroppedEvent(At, new ObcButtonDropped(ObcButtons.SteerRight, true, "no client connected")));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Dropped, "A pressed → steer right", "Dropped: MyWhoosh not connected", "–"), Assert.Single(_entries));
    }

    [Theory]
    [InlineData(ObcButtons.SteerLeft, true, "Steer left pressed")]
    [InlineData(ObcButtons.SteerRight, false, "Steer right released")]
    public void Unmatched_steering_message_names_the_obc_action(byte button, bool pressed, string expected)
    {
        _log.Handle(new ButtonDroppedEvent(At, new ObcButtonDropped(button, pressed, "write to the client failed")));

        Assert.Equal(expected, Assert.Single(_entries).Event);
    }

    [Fact]
    public void Dropped_press_reads_mywhoosh_not_connected()
    {
        _log.Handle(Button(ClickV2Buttons.B, ButtonEventKind.Press, ButtonAction.ShiftDown));
        _log.Handle(new ButtonDroppedEvent(At, new ObcButtonDropped(ObcButtons.ShiftDown, true, "no client connected")));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Dropped, "B pressed → shift down", "Dropped: MyWhoosh not connected", "–"), Assert.Single(_entries));
        Assert.Equal(LogLevel.Warning, _logger.Entries[0].Level);
    }

    [Fact]
    public void Other_drop_reasons_are_given_as_they_are()
    {
        _log.Handle(new ButtonDroppedEvent(At, new ObcButtonDropped(ObcButtons.ShiftDown, false, "write to the client failed")));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Dropped, "Shift down released", "Dropped: write to the client failed", "–"), Assert.Single(_entries));
    }

    [Fact]
    public void Shift_rows_are_matched_in_order()
    {
        _log.Handle(Button(ClickV2Buttons.B, ButtonEventKind.Press, ButtonAction.ShiftDown));
        _log.Handle(Button(ClickV2Buttons.Y, ButtonEventKind.Press, ButtonAction.ShiftUp));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.ShiftUp, true, TimeSpan.FromMilliseconds(1))));
        _log.Handle(new ButtonSentEvent(At, new ObcButtonSent(ObcButtons.ShiftDown, true, TimeSpan.FromMilliseconds(2))));

        Assert.Equal(["Y pressed → shift up", "B pressed → shift down"], _entries.Select(e => e.Event));
    }

    [Fact]
    public void Button_without_an_action_reads_no_action()
    {
        _log.Handle(Button(ClickV2Buttons.Plus, ButtonEventKind.Press, ButtonAction.None));
        _log.Handle(Button(ClickV2Buttons.Plus, ButtonEventKind.Release, ButtonAction.None));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Info, "Plus pressed", "No action", "–"),
                new ActivityEntry(At, ActivityKind.Info, "Plus released", "No action", "–"),
            ],
            _entries);
    }

    [Fact]
    public void Connection_rows_follow_the_approved_frames()
    {
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Connecting, Address));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Connecting, Address));
        _log.Handle(new ControllerConnectedEvent(At, Address, ConnectOutcome.Ready, [0x52], 80, "1.2.0", true));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Ready, Address));
        _log.Handle(new ControllerDroppedEvent(At, TimeSpan.FromSeconds(60.4)));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Asleep, Address));
        _log.Handle(new ControllerWokeEvent(At));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Connecting, Address));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Info, "Connecting to controller", "F4:C4:59:3F:09:94"),
                new ActivityEntry(At, ActivityKind.Info, "Controller connected", "Zwift Click V2 · right unit"),
                new ActivityEntry(At, ActivityKind.Debug, "Controller details", "F4:C4:59:3F:09:94 · battery 80 % · firmware 1.2.0 · fast link granted"),
                new ActivityEntry(At, ActivityKind.Info, "Controller link dropped", "Asleep after 60 s without a press"),
                new ActivityEntry(At, ActivityKind.Info, "Controller found", "Woken by a button press"),
                new ActivityEntry(At, ActivityKind.Info, "Connecting to controller", "F4:C4:59:3F:09:94"),
            ],
            _entries);
    }

    [Fact]
    public void Drop_with_no_press_says_so()
    {
        _log.Handle(new ControllerDroppedEvent(At, null));

        Assert.Equal("No button pressed since connecting", Assert.Single(_entries).Details);
    }

    [Fact]
    public void Handshake_failure_logs_the_bytes_received()
    {
        _log.Handle(new ControllerConnectedEvent(At, Address, ConnectOutcome.HandshakeFailed, [0x52, 0x69, 0x64, 0x65, 0x4F, 0x6E, 0x00], null, null, null));
        _log.Handle(new ControllerConnectedEvent(At, Address, ConnectOutcome.HandshakeFailed, [], null, null, false));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Warning, "Controller handshake failed", "Received: 52 69 64 65 4F 6E 00"), _entries[2]);
        Assert.Equal("F4:C4:59:3F:09:94 · battery unknown · firmware unknown · fast link unknown", _entries[1].Details);
        Assert.Equal("Received: nothing", _entries[5].Details);
        Assert.Contains("fast link refused", _entries[4].Details, StringComparison.Ordinal);
    }

    [Fact]
    public void Connect_failure_is_an_error_with_the_retry_delay()
    {
        _log.Handle(new ConnectFailedEvent(At, TimeSpan.FromSeconds(5)));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Error, "Could not connect", "Trying again in 5 s"), Assert.Single(_entries));
        Assert.Equal(LogLevel.Error, _logger.Entries[0].Level);
    }

    [Fact]
    public void Adapter_rows_use_the_error_wording()
    {
        _log.Handle(new AdapterEvent(At, BluetoothAdapterState.Missing));
        _log.Handle(new AdapterEvent(At, BluetoothAdapterState.Off));
        _log.Handle(new AdapterEvent(At, BluetoothAdapterState.On));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Error, "No Bluetooth adapter found", ""),
                new ActivityEntry(At, ActivityKind.Error, "Bluetooth is off", ""),
                new ActivityEntry(At, ActivityKind.Info, "Bluetooth is on", ""),
            ],
            _entries);
    }

    [Fact]
    public void Bluetooth_off_while_connected_logs_the_dropped_link_first()
    {
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Ready, Address));
        _log.Handle(new AdapterEvent(At, BluetoothAdapterState.Off));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Info, "Controller link dropped", "Bluetooth turned off"),
                new ActivityEntry(At, ActivityKind.Error, "Bluetooth is off", ""),
            ],
            _entries);
    }

    [Fact]
    public void Forgetting_the_controller_is_logged_once()
    {
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.NoController, null));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Ready, Address));
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.NoController, null));

        Assert.Equal(["No controller chosen"], _entries.Select(e => e.Event));
    }

    [Fact]
    public void Stopping_with_a_chosen_controller_does_not_say_none_is_chosen()
    {
        // Regression (9.3): sleep and closing the app logged "No controller chosen".
        _log.Handle(new LinkStateEvent(At, ControllerLinkState.Ready, Address));
        _entries.Clear();

        _log.Handle(new LinkStateEvent(At, ControllerLinkState.NoController, Address));

        Assert.Empty(_entries);
    }

    [Fact]
    public void Server_rows_show_the_port_used()
    {
        _log.Handle(new ServerWarningEvent(At, "Port 47811 is in use"));
        _log.Handle(new ServerStartedEvent(At, new ListenResult(51234, 47811, PreferredPortInUse: true)));
        _log.Handle(new ServerStoppedEvent(At));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Warning, "Port 47811 is in use", "Using port 51234"),
                new ActivityEntry(At, ActivityKind.Info, "Advertising started", "OpenBikeClick on port 51234"),
                new ActivityEntry(At, ActivityKind.Info, "Advertising stopped", ""),
            ],
            _entries);
    }

    [Fact]
    public void Client_rows_carry_the_app_info_and_the_reason()
    {
        _log.Handle(new ClientConnectedEvent(At, new ObcClientChange("192.168.1.20:50807", null)));
        _log.Handle(new AppInfoEvent(At, new ObcAppInfo("com.mywhoosh", "4.2.1", [0x01, 0x02])));
        _log.Handle(new ClientDisconnectedEvent(At, new ObcClientChange("192.168.1.20:50807", "closed by the client")));

        Assert.Equal(
            [
                new ActivityEntry(At, ActivityKind.Info, "Client connected", "192.168.1.20:50807"),
                new ActivityEntry(At, ActivityKind.Info, "MyWhoosh connected", "com.mywhoosh · version 4.2.1 · buttons 01, 02"),
                new ActivityEntry(At, ActivityKind.Info, "MyWhoosh disconnected", "192.168.1.20:50807: closed by the client"),
            ],
            _entries);
    }

    [Fact]
    public void Missing_steering_support_lists_the_reported_buttons()
    {
        _log.Handle(new AppInfoEvent(At, new ObcAppInfo("other", "1", [0x01, 0x02, 0x18])));
        _log.Handle(new ServerWarningEvent(At, ObcServer.NoSteeringSupportWarning));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Warning, "App Info without steering buttons", "Buttons: 01, 02, 18"), _entries[1]);
        Assert.Equal(LogLevel.Warning, _logger.Entries[1].Level);
    }

    [Fact]
    public void Missing_shift_support_lists_the_reported_buttons()
    {
        _log.Handle(new ServerWarningEvent(At, ObcServer.NoShiftSupportWarning));
        _log.Handle(new AppInfoEvent(At, new ObcAppInfo("other", "1", [])));
        _log.Handle(new AppInfoEvent(At, new ObcAppInfo("other", "1", [0x10, 0x11])));
        _log.Handle(new ServerWarningEvent(At, ObcServer.NoShiftSupportWarning));
        _log.Handle(new ServerWarningEvent(At, "mDNS advertisement failed: busy"));

        Assert.Equal(new ActivityEntry(At, ActivityKind.Warning, "App Info without shift buttons", "Buttons: unknown"), _entries[0]);
        Assert.Equal("other · version 1 · buttons none", _entries[1].Details);
        Assert.Equal(new ActivityEntry(At, ActivityKind.Warning, "App Info without shift buttons", "Buttons: 10, 11"), _entries[3]);
        Assert.Equal(new ActivityEntry(At, ActivityKind.Warning, "mDNS advertisement failed: busy", ""), _entries[4]);
    }

    [Fact]
    public void Link_interval_change_is_a_debug_entry()
    {
        _log.Handle(new LinkIntervalEvent(At, TimeSpan.FromMilliseconds(15)));

        var entry = Assert.Single(_entries);
        Assert.Equal("Link interval changed", entry.Event);
        Assert.Equal("15 ms", entry.Details);
        Assert.False(entry.ShownInWindow);
    }

    [Fact]
    public void Obc_traffic_and_battery_are_debug_entries()
    {
        _log.Handle(new ObcTrafficEvent(At, new ObcTraffic(At, Outgoing: true, [0x01, 0x02, 0x01])));
        _log.Handle(new ObcTrafficEvent(At, new ObcTraffic(At, Outgoing: false, [0x03])));
        _log.Handle(new BatteryEvent(At, 90));

        Assert.All(_entries, e => Assert.False(e.ShownInWindow));
        Assert.Equal(["OBC out", "OBC in", "Battery"], _entries.Select(e => e.Event));
        Assert.Equal("01 02 01", _entries[0].Details);
        Assert.All(_logger.Entries, e => Assert.Equal(LogLevel.Debug, e.Level));
    }

    [Fact]
    public void Raw_dump_is_written_only_while_the_switch_is_on()
    {
        var record = new RawTrafficRecord(At, RawDirection.Notification, "00000002-19ca-4651-86e5-fa29dcdd09d1", [0x23, 0x08, 0xFF]);

        _log.Handle(new RawTrafficEvent(At, record));
        _log.RawDump = true;
        _log.Handle(new RawTrafficEvent(At, record));
        _log.RawDump = false;
        _log.Handle(new RawTrafficEvent(At, record));

        var entry = Assert.Single(_entries);
        Assert.Equal(ActivityKind.Debug, entry.Kind);
        Assert.Equal(RawDumpFormat.Format(record), entry.Details);
        Assert.Contains("00000002-19ca-4651-86e5-fa29dcdd09d1\t23 08 FF", entry.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void Firewall_hint_and_power_rows()
    {
        _log.Handle(new FirewallHintEvent(At, Shown: true));
        _log.Handle(new FirewallHintEvent(At, Shown: false));
        _log.Handle(new PowerEvent(At, Suspending: true));
        _log.Handle(new PowerEvent(At, Suspending: false));

        Assert.Equal(["MyWhoosh has not connected yet", "Windows is going to sleep", "Windows resumed"], _entries.Select(e => e.Event));
    }

    [Fact]
    public void Added_entries_reach_the_logger_and_the_sinks()
    {
        _log.Add(new ActivityEntry(At, ActivityKind.Warning, "Settings file damaged", "Starting with defaults"));

        Assert.Single(_entries);
        Assert.Equal((LogLevel.Warning, "Settings file damaged | Starting with defaults | "), Assert.Single(_logger.Entries));
    }

    [Fact]
    public async Task Attach_logs_runtime_events()
    {
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(At);
        await using var runtime = new BridgeRuntime(new FakeTransport(), new FakeAdapterMonitor(), new FakePowerEvents(), () => new ObcServer(new InMemoryObcListener(), new RecordingAdvertiser(), new ObcServerOptions { DeviceId = "X" }, time), time);
        _log.Attach(runtime);

        await runtime.StartAsync(null, TestContext.Current.CancellationToken);

        Assert.Contains(_entries, e => e.Event == "Advertising started");
    }

    private static ButtonChangedEvent Button(ClickV2Buttons button, ButtonEventKind kind, ButtonAction action) =>
        new(At, new ControllerButtonEvent(new ButtonEvent(button, kind, At), action, 0));
}
