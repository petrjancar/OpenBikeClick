using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

public sealed class StatusViewModelTests
{
    private const ulong Address = 0xF4C4593A217C;
    private const string AddressText = "F4:C4:59:3A:21:7C";
    private const string Unit = "Zwift Click V2 · right unit";
    private const string Advertised = "Advertised as OpenBikeClick · port 47811";

    private readonly FakeRuntime _runtime = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly RecordingActions _actions = new();
    private readonly FakeMyWhooshApp _myWhooshApp = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ActivityList _log = new();
    private readonly StatusViewModel _status;

    public StatusViewModelTests()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("CET-ish", TimeSpan.FromHours(1), "CET-ish", "CET-ish"));
        _status = new StatusViewModel(_runtime, _log, _dispatcher, _actions, _myWhooshApp, _time);
    }

    [Fact]
    public void Riding_shows_connected_with_unit_battery_and_address()
    {
        Set(ControllerLinkState.Ready, battery: 80);

        Assert.Equal(new StatusCard(CardTone.Ok, "Connected", Unit, AddressText, "Battery 80 %"), _status.Controller);
    }

    [Fact]
    public void Connected_card_has_no_action_button()
    {
        Set(ControllerLinkState.Ready, battery: 80);

        Assert.False(_status.Controller.HasAction);
        Assert.True(_status.Controller.HasBattery);
        Assert.True(_status.Controller.HasLine2);
    }

    [Fact]
    public void No_controller_card_has_only_the_action()
    {
        _runtime.Target = null;
        Refresh();

        Assert.True(_status.Controller.HasAction);
        Assert.False(_status.Controller.HasBattery);
        Assert.False(_status.Controller.HasLine2);
    }

    [Fact]
    public void Message_bar_without_action_has_no_button()
    {
        Set(ControllerLinkState.HandshakeFailed);

        Assert.False(Assert.Single(_status.Messages).HasAction);
    }

    [Fact]
    public void Battery_is_left_out_until_known()
    {
        Set(ControllerLinkState.Ready);

        Assert.Null(_status.Controller.Battery);
    }

    [Fact]
    public void Asleep_controller_asks_for_a_button_press()
    {
        Set(ControllerLinkState.Asleep);

        Assert.Equal(new StatusCard(CardTone.Idle, "Asleep", "Press any button on it to wake it.", AddressText), _status.Controller);
    }

    [Fact]
    public void Connecting_shows_the_unit_and_address()
    {
        Set(ControllerLinkState.Connecting);

        Assert.Equal(new StatusCard(CardTone.Busy, "Connecting…", Unit, AddressText), _status.Controller);
    }

    [Fact]
    public void No_controller_offers_choose_controller_which_opens_devices()
    {
        _runtime.Target = null;
        Refresh();

        Assert.Equal(
            new StatusCard(CardTone.None, "No controller", "Choose your Zwift Click V2 (right unit) to start.", "", Action: "Choose controller"),
            _status.Controller);
        _status.ChooseControllerCommand.Execute(null);
        Assert.Equal(["devices"], _actions.Calls);
    }

    [Fact]
    public void No_controller_shows_choose_controller_and_not_connect()
    {
        _runtime.Target = null;
        Refresh();

        Assert.True(_status.IsChooseControllerAction);
        Assert.False(_status.IsConnectAction);
    }

    [Fact]
    public void Waiting_for_a_manual_connect_offers_connect()
    {
        Set(ControllerLinkState.WaitingForConnect);

        Assert.Equal(
            new StatusCard(CardTone.Idle, "Not connected", Unit, "Press Connect when you are ready to ride.", Action: "Connect"),
            _status.Controller);
        Assert.True(_status.IsConnectAction);
        Assert.False(_status.IsChooseControllerAction);
    }

    [Fact]
    public async Task Connect_on_the_card_connects_the_controller()
    {
        Set(ControllerLinkState.WaitingForConnect);

        await _status.ConnectCommand.ExecuteAsync(null);

        Assert.Equal(1, _runtime.Connects);
        Assert.Empty(_actions.Calls);
    }

    [Theory]
    [InlineData(ControllerLinkState.Connecting)]
    [InlineData(ControllerLinkState.Ready)]
    [InlineData(ControllerLinkState.Asleep)]
    [InlineData(ControllerLinkState.ConnectFailed)]
    [InlineData(ControllerLinkState.Unavailable)]
    public void Other_states_offer_no_card_action(ControllerLinkState state)
    {
        Set(state);

        Assert.False(_status.IsConnectAction);
        Assert.False(_status.IsChooseControllerAction);
    }

    [Fact]
    public void Handshake_failure_shows_connected_with_a_warning()
    {
        Set(ControllerLinkState.HandshakeFailed, battery: 80);

        Assert.Equal(new StatusCard(CardTone.Warning, "Connected", Unit, "Handshake not answered", "Battery 80 %"), _status.Controller);
        Assert.Equal(
            [new MessageBarModel(MessageSeverity.Warning, "Controller handshake failed", "Buttons may still work. The bytes received are in the log.")],
            _status.Messages);
    }

    [Fact]
    public void Connect_failure_shows_not_connected_and_try_again()
    {
        Set(ControllerLinkState.ConnectFailed);

        Assert.Equal(new StatusCard(CardTone.Error, "Not connected", Unit, AddressText), _status.Controller);
        var bar = Assert.Single(_status.Messages);
        Assert.Equal(new MessageBarModel(MessageSeverity.Error, "", "Could not connect; make sure the controller is not paired in another app", MessageAction.TryAgain), bar);
        Assert.Equal("Try again", bar.ActionText);
        Assert.True(bar.HasAction);

        _status.MessageActionCommand.Execute(bar);
        Assert.Equal(1, _runtime.Retries);
    }

    [Fact]
    public void No_adapter_is_an_error_without_an_action()
    {
        _runtime.Adapter = BluetoothAdapterState.Missing;
        Set(ControllerLinkState.Unavailable);

        Assert.Equal(new StatusCard(CardTone.Error, "Unavailable", "No Bluetooth adapter", ""), _status.Controller);
        var bar = Assert.Single(_status.Messages);
        Assert.Equal(new MessageBarModel(MessageSeverity.Error, "No Bluetooth adapter found", "OpenBikeClick needs Bluetooth LE to reach the controller."), bar);
        Assert.Null(bar.ActionText);
    }

    [Fact]
    public void Bluetooth_off_links_to_the_bluetooth_settings()
    {
        _runtime.Adapter = BluetoothAdapterState.Off;
        Set(ControllerLinkState.Unavailable);

        Assert.Equal(new StatusCard(CardTone.Error, "Unavailable", Unit, "Bluetooth is off"), _status.Controller);
        var bar = Assert.Single(_status.Messages);
        Assert.Equal(new MessageBarModel(MessageSeverity.Error, "Bluetooth is off", "Turn it on to connect the controller.", MessageAction.OpenBluetoothSettings), bar);
        Assert.Equal("Open Bluetooth settings", bar.ActionText);

        _status.MessageActionCommand.Execute(bar);
        Assert.Equal(["bluetooth settings"], _actions.Calls);
    }

    [Fact]
    public void Bluetooth_off_without_a_controller_still_shows_the_message()
    {
        _runtime.Adapter = BluetoothAdapterState.Off;
        _runtime.Target = null;
        Refresh();

        Assert.Equal("No controller", _status.Controller.State);
        Assert.Equal(["Bluetooth is off"], _status.Messages.Select(m => m.Title));
    }

    [Fact]
    public void Message_disappears_when_its_cause_is_gone()
    {
        _runtime.Adapter = BluetoothAdapterState.Off;
        Set(ControllerLinkState.Unavailable);
        var changes = 0;
        _status.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(StatusViewModel.Messages) ? 1 : 0;

        _runtime.Adapter = BluetoothAdapterState.On;
        Set(ControllerLinkState.Ready);

        Assert.Empty(_status.Messages);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Two_messages_put_the_error_first()
    {
        _runtime.Adapter = BluetoothAdapterState.Off;
        _runtime.Listen = new ListenResult(51234, 47811, PreferredPortInUse: true);
        Set(ControllerLinkState.Unavailable);

        Assert.Equal(
            [
                new MessageBarModel(MessageSeverity.Error, "Bluetooth is off", "Turn it on to connect the controller.", MessageAction.OpenBluetoothSettings),
                new MessageBarModel(MessageSeverity.Warning, "Port 47811 is in use", "Using port 51234 instead. MyWhoosh finds the new port by itself."),
            ],
            _status.Messages);
        Assert.Equal("Advertised as OpenBikeClick · port 51234", _status.MyWhoosh.Line2);
    }

    [Fact]
    public void All_messages_come_in_order()
    {
        _runtime.Adapter = BluetoothAdapterState.Missing;
        _runtime.Listen = new ListenResult(51234, 47811, PreferredPortInUse: true);
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", [0x10]);
        _runtime.FirewallHintShown = true;
        Set(ControllerLinkState.ConnectFailed);

        Assert.Equal(
            ["No Bluetooth adapter found", "", "Port 47811 is in use", "MyWhoosh did not report shift support", "MyWhoosh did not report steering support", "MyWhoosh has not connected yet."],
            _status.Messages.Select(m => m.Title));
    }

    [Fact]
    public void Waiting_for_mywhoosh_shows_the_advertised_name_and_port()
    {
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Idle, "Waiting for MyWhoosh", "On MyWhoosh's pairing screen, search for OpenBikeControl devices and accept OpenBikeClick.", Advertised), _status.MyWhoosh);
    }

    [Fact]
    public void Mywhoosh_connected_shows_app_id_and_version()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("com.mywhoosh", "4.2.1", [0x01, 0x02, 0x18, 0x19]);
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Ok, "Connected", "com.mywhoosh · version 4.2.1", Advertised), _status.MyWhoosh);
        Assert.Empty(_status.Messages);
    }

    [Fact]
    public void Client_without_app_info_yet_is_connected()
    {
        _runtime.IsClientConnected = true;
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Ok, "Connected", "Waiting for its App Info", Advertised), _status.MyWhoosh);
    }

    [Fact]
    public void Client_without_shift_buttons_is_a_warning()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", [0x10, 0x11, 0x18, 0x19]);
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Warning, "Connected", "other · version 1.0", "Reported buttons do not include shift up or shift down"), _status.MyWhoosh);
        Assert.Equal([new MessageBarModel(MessageSeverity.Warning, "MyWhoosh did not report shift support", "Shifts are still sent.")], _status.Messages);
    }

    [Fact]
    public void Client_without_steering_buttons_is_a_warning()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", [0x01, 0x02, 0x18]);
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Warning, "Connected", "other · version 1.0", "Reported buttons do not include steer left or steer right"), _status.MyWhoosh);
        Assert.Equal([new MessageBarModel(MessageSeverity.Warning, "MyWhoosh did not report steering support", "Steering is still sent.")], _status.Messages);
    }

    [Fact]
    public void Client_without_shift_and_steering_buttons_shows_both_warnings()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", [0x10, 0x11]);
        Refresh();

        Assert.Equal(new StatusCard(CardTone.Warning, "Connected", "other · version 1.0", "Reported buttons do not include shifting or steering"), _status.MyWhoosh);
        Assert.Equal(
            [
                new MessageBarModel(MessageSeverity.Warning, "MyWhoosh did not report shift support", "Shifts are still sent."),
                new MessageBarModel(MessageSeverity.Warning, "MyWhoosh did not report steering support", "Steering is still sent."),
            ],
            _status.Messages);
    }

    [Fact]
    public void Client_with_an_empty_button_list_is_ok()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", []);
        Refresh();

        Assert.Equal(CardTone.Ok, _status.MyWhoosh.Tone);
        Assert.Empty(_status.Messages);
    }

    [Fact]
    public void Steering_warning_goes_away_when_the_client_disconnects()
    {
        _runtime.IsClientConnected = true;
        _runtime.ClientAppInfo = new ObcAppInfo("other", "1.0", [0x01, 0x02]);
        Refresh();
        _runtime.IsClientConnected = false;
        _runtime.ClientAppInfo = null;
        Refresh();

        Assert.Equal(CardTone.Idle, _status.MyWhoosh.Tone);
        Assert.Empty(_status.Messages);
    }

    [Fact]
    public void Firewall_hint_after_two_minutes_shows_since_when()
    {
        _runtime.ServerStartedAt = new DateTimeOffset(2026, 12, 11, 17, 30, 2, TimeSpan.Zero);
        _runtime.FirewallHintShown = true;
        Refresh();

        Assert.Equal(
            [new MessageBarModel(MessageSeverity.Info, "MyWhoosh has not connected yet.", "If MyWhoosh's search for OpenBikeControl devices doesn't find OpenBikeClick, check that Windows Firewall allows OpenBikeClick on private networks.")],
            _status.Messages);
        Assert.Equal("Waiting since 18:30", _status.MyWhoosh.Line1);
    }

    [Fact]
    public void Firewall_hint_disappears_when_a_client_connects()
    {
        _runtime.FirewallHintShown = true;
        Refresh();

        _runtime.FirewallHintShown = false;
        _runtime.IsClientConnected = true;
        Refresh();

        Assert.Empty(_status.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_mywhoosh_is_enabled_while_it_is_not_running(bool firewallHint)
    {
        _runtime.FirewallHintShown = firewallHint;
        Refresh();

        Assert.True(_status.OpenMyWhooshCommand.CanExecute(null));
        Assert.Equal("", _status.OpenMyWhooshHint);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_mywhoosh_is_disabled_while_it_runs_connected_or_not(bool connected)
    {
        _runtime.IsClientConnected = connected;
        Become(MyWhooshState.Running);

        Assert.False(_status.OpenMyWhooshCommand.CanExecute(null));
        Assert.Equal("MyWhoosh is running.", _status.OpenMyWhooshHint);
    }

    [Fact]
    public void Open_mywhoosh_is_disabled_when_it_is_not_installed()
    {
        Become(MyWhooshState.NotInstalled);

        Assert.False(_status.OpenMyWhooshCommand.CanExecute(null));
        Assert.Equal("MyWhoosh is not installed.", _status.OpenMyWhooshHint);
    }

    [Theory]
    [InlineData(MyWhooshState.Running)]
    [InlineData(MyWhooshState.NotInstalled)]
    public void Open_mywhoosh_is_enabled_again_after_it_closes_or_is_installed(MyWhooshState before)
    {
        Become(before);
        Become(MyWhooshState.NotRunning);

        Assert.True(_status.OpenMyWhooshCommand.CanExecute(null));
        Assert.Equal("", _status.OpenMyWhooshHint);
    }

    [Fact]
    public void Mywhoosh_state_changes_reach_the_button_on_the_ui_thread()
    {
        var hints = new List<string>();
        var canExecute = new List<bool>();
        _status.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StatusViewModel.OpenMyWhooshHint))
            {
                hints.Add(_status.OpenMyWhooshHint);
            }
        };
        _status.OpenMyWhooshCommand.CanExecuteChanged += (_, _) => canExecute.Add(_status.OpenMyWhooshCommand.CanExecute(null));

        _myWhooshApp.Become(MyWhooshState.Running);
        Assert.Empty(hints);
        Assert.Empty(canExecute);

        _dispatcher.RunAll();
        Assert.Equal(["MyWhoosh is running."], hints);
        Assert.Equal([false], canExecute);
    }

    [Fact]
    public async Task Two_quick_clicks_open_mywhoosh_once()
    {
        _myWhooshApp.Gate = new TaskCompletionSource<bool>();

        var first = _status.OpenMyWhooshCommand.ExecuteAsync(null);
        Assert.False(_status.OpenMyWhooshCommand.CanExecute(null));
        if (_status.OpenMyWhooshCommand.CanExecute(null))
        {
            _status.OpenMyWhooshCommand.Execute(null);
        }

        _myWhooshApp.Gate.SetResult(true);
        await first;

        Assert.Equal(1, _myWhooshApp.Opened);
        Assert.Empty(_status.Messages);
    }

    [Fact]
    public async Task Failed_open_shows_a_message_after_the_other_errors()
    {
        _myWhooshApp.CanStart = false;
        _runtime.Listen = new(47812, 47811, PreferredPortInUse: true);
        Set(ControllerLinkState.ConnectFailed);

        await _status.OpenMyWhooshCommand.ExecuteAsync(null);

        Assert.Equal(3, _status.Messages.Count);
        Assert.Equal(new MessageBarModel(MessageSeverity.Error, "Could not open MyWhoosh", "Start it from the Start menu."), _status.Messages[1]);
        Assert.Equal(MessageSeverity.Warning, _status.Messages[2].Severity);
        Assert.True(_status.OpenMyWhooshCommand.CanExecute(null));
    }

    [Fact]
    public async Task Next_click_removes_the_failed_open_message()
    {
        _myWhooshApp.CanStart = false;
        await _status.OpenMyWhooshCommand.ExecuteAsync(null);
        Assert.Single(_status.Messages);

        _myWhooshApp.Gate = new TaskCompletionSource<bool>();
        var second = _status.OpenMyWhooshCommand.ExecuteAsync(null);
        Assert.Empty(_status.Messages);

        _myWhooshApp.Gate.SetResult(true);
        await second;
        Assert.Empty(_status.Messages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Failed_open_message_disappears_for_good_once_mywhoosh_connects_or_runs(bool connects)
    {
        _myWhooshApp.CanStart = false;
        await _status.OpenMyWhooshCommand.ExecuteAsync(null);
        Assert.Single(_status.Messages);

        _runtime.IsClientConnected = connects;
        Become(connects ? MyWhooshState.NotRunning : MyWhooshState.Running);
        Assert.Empty(_status.Messages);

        _runtime.IsClientConnected = false;
        Become(MyWhooshState.NotRunning);
        Assert.Empty(_status.Messages);
    }

    [Fact]
    public void Stopped_server_is_not_advertised()
    {
        _runtime.Listen = null;
        Refresh();

        Assert.Equal("Not advertised", _status.MyWhoosh.Line2);
    }

    [Fact]
    public void Runtime_events_refresh_on_the_ui_thread()
    {
        Set(ControllerLinkState.Connecting);

        _runtime.LinkState = ControllerLinkState.Ready;
        _runtime.Changed();
        Assert.Equal("Connecting…", _status.Controller.State);

        _dispatcher.RunAll();
        Assert.Equal("Connected", _status.Controller.State);
    }

    [Fact]
    public void Live_log_shows_shifts_newest_first_without_debug_entries()
    {
        var log = new ActivityLog(new RecordingLogger());
        _log.Attach(log, _dispatcher);
        var at = DateTimeOffset.UnixEpoch;

        log.Add(new ActivityEntry(at, ActivityKind.Dropped, "B pressed → shift down", "Dropped: MyWhoosh not connected", "–"));
        log.Add(new ActivityEntry(at, ActivityKind.Debug, "OBC out", "01 01 01"));
        log.Add(new ActivityEntry(at, ActivityKind.Sent, "Y pressed → shift up", "Sent", "1.2 ms"));
        Assert.Empty(_status.Log);
        _dispatcher.RunAll();

        Assert.Equal(["Y pressed → shift up", "B pressed → shift down"], _status.Log.Select(e => e.Event));
        Assert.Equal("1.2 ms", _status.Log[0].Latency);
        Assert.Equal("Dropped: MyWhoosh not connected", _status.Log[1].Details);
    }

    private void Set(ControllerLinkState state, int? battery = null)
    {
        _runtime.Target = Address;
        _runtime.LinkState = state;
        _runtime.BatteryPercent = battery;
        Refresh();
    }

    private void Become(MyWhooshState state)
    {
        _myWhooshApp.Become(state);
        _dispatcher.RunAll();
    }

    private void Refresh()
    {
        _runtime.Changed();
        _dispatcher.RunAll();
    }
}
