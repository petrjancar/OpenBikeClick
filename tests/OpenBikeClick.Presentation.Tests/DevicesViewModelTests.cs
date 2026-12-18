using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Settings;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

public sealed class DevicesViewModelTests : IDisposable
{
    private const ulong Saved = 0xF4C4593A217C;
    private const ulong Other = 0xF4C4598E05D2;
    private const ulong Left = 0xF4C459925188;

    private readonly FakeRuntime _runtime = new();
    private readonly FakeSettingsStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly InlineDispatcher _dispatcher = new();
    private DevicesViewModel? _devices;

    public void Dispose() => _devices?.Dispose();

    [Fact]
    public void Page_texts_follow_the_approved_wording()
    {
        Assert.Equal("Only the right-hand Zwift Click V2 is listed. Connect it here only: do not pair it in Windows, MyWhoosh, Zwift or Zwift Companion.", DevicesViewModel.PairingHint);
        Assert.Equal("No controllers found yet", DevicesViewModel.EmptyTitle);
        Assert.Equal("Press any button on your Zwift Click V2 to wake it. It shows up here within a few seconds.", DevicesViewModel.EmptyMessage);
    }

    [Fact]
    public void Scan_lists_right_hand_units_with_the_remembered_one_saved()
    {
        var devices = Create(remembered: Saved);

        devices.ScanCommand.Execute(null);
        Advertise(Saved, 0x0A, -61);
        Advertise(Other, 0x0A, -70);
        Advertise(Other, 0x0A, -68);

        Assert.True(devices.IsScanning);
        Assert.Equal(["F4:C4:59:3A:21:7C", "F4:C4:59:8E:05:D2"], devices.Items.Select(i => i.AddressText));
        Assert.Equal([true, false], devices.Items.Select(i => i.IsSaved));
        Assert.Equal("-68 dBm", devices.Items[1].RssiText);
        Assert.Equal("Zwift Click V2 · right unit", devices.Items[1].Title);
    }

    [Fact]
    public void Left_hand_unit_and_other_controllers_are_not_listed()
    {
        var devices = Create();

        devices.StartScan();
        Advertise(Left, 0x0B, -60);
        Advertise(Other, 0x09, -60);

        Assert.Empty(devices.Items);
        Assert.True(devices.IsEmpty);
    }

    [Fact]
    public void Scan_stops_after_thirty_seconds_and_can_run_again()
    {
        var devices = Create();
        devices.StartScan();
        Assert.False(devices.ScanCommand.CanExecute(null));
        Assert.True(_runtime.FakeTransport.Scanning);

        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.False(devices.IsScanning);
        Assert.False(_runtime.FakeTransport.Scanning);
        Assert.True(devices.ScanCommand.CanExecute(null));
        Advertise(Other, 0x0A, -60);
        Assert.Empty(devices.Items);
    }

    [Fact]
    public void Starting_a_second_scan_while_scanning_does_nothing()
    {
        var devices = Create();

        devices.StartScan();
        devices.StartScan();

        Assert.Single(_runtime.FakeTransport.Log, l => l == "scan start");
    }

    [Fact]
    public void Stopping_the_scan_leaves_the_reconnect_scan_running()
    {
        var devices = Create();
        _runtime.FakeTransport.StartScanning();

        devices.StartScan();
        devices.StopScan();

        Assert.True(_runtime.FakeTransport.Scanning);
    }

    [Fact]
    public async Task Connect_remembers_the_controller_and_retargets()
    {
        var devices = Create(remembered: Saved);
        devices.StartScan();
        Advertise(Other, 0x0A, -60);

        await devices.ConnectCommand.ExecuteAsync(devices.Items[1]);

        Assert.Equal([Other], _runtime.Targets);
        Assert.Equal(new RememberedController(Other, ControllerModel.ClickV2, ControllerSide.Right, "Zwift Click"), _store.Saved[^1].Controller);
        Assert.Equal([false, true], devices.Items.Select(i => i.IsSaved));
    }

    [Fact]
    public void Connect_button_is_disabled_as_soon_as_connect_is_pressed()
    {
        var devices = Create();
        devices.StartScan();
        Advertise(Other, 0x0A, -60);
        var item = devices.Items[0];
        Assert.True(item.CanConnect);
        _runtime.TargetGate = new TaskCompletionSource();

        var connecting = devices.ConnectCommand.ExecuteAsync(item);

        Assert.False(item.CanConnect);
        _runtime.TargetGate.SetResult();
        Assert.True(connecting.IsCompleted);
    }

    [Fact]
    public void Saved_controller_shows_connecting_until_ready()
    {
        var devices = Create(remembered: Saved);
        var item = devices.Items[0];
        _runtime.Target = Saved;

        _runtime.LinkState = ControllerLinkState.Connecting;
        _runtime.Changed();
        Assert.True(item.IsConnecting);
        Assert.False(item.CanConnect);

        _runtime.LinkState = ControllerLinkState.Ready;
        _runtime.Changed();
        Assert.False(item.IsConnecting);
        Assert.True(item.IsConnected);
    }

    [Fact]
    public async Task Forgotten_controller_can_be_connected_again()
    {
        var devices = Create(remembered: Saved);
        devices.StartScan();
        Advertise(Saved, 0x0A, -60);

        await devices.ForgetCommand.ExecuteAsync(devices.Items[0]);

        Assert.True(devices.Items[0].CanConnect);
    }

    [Fact]
    public void Connected_controller_is_marked_once_ready()
    {
        var devices = Create(remembered: Saved);
        _runtime.Target = Saved;

        _runtime.LinkState = ControllerLinkState.Connecting;
        _runtime.Changed();
        Assert.False(devices.Items[0].IsConnected);

        _runtime.LinkState = ControllerLinkState.Ready;
        _runtime.Changed();
        Assert.True(devices.Items[0].IsConnected);
    }

    [Fact]
    public async Task Forget_clears_the_saved_controller_and_stops_connecting()
    {
        var devices = Create(remembered: Saved, rawDump: true);

        await devices.ForgetCommand.ExecuteAsync(devices.Items[0]);

        Assert.Equal([(ulong?)null], _runtime.Targets);
        Assert.Equal(new AppSettings(null, RawDump: true), _store.Saved[^1]);
        Assert.Empty(devices.Items);
        Assert.True(devices.IsEmpty);
    }

    [Fact]
    public async Task Forgotten_controller_seen_in_the_scan_stays_listed()
    {
        var devices = Create(remembered: Saved);
        devices.StartScan();
        Advertise(Saved, 0x0A, -60);

        await devices.ForgetCommand.ExecuteAsync(devices.Items[0]);

        var item = Assert.Single(devices.Items);
        Assert.False(item.IsSaved);
    }

    [Fact]
    public async Task Forget_of_a_controller_that_is_not_saved_does_nothing()
    {
        var devices = Create(remembered: Saved);
        devices.StartScan();
        Advertise(Other, 0x0A, -60);

        await devices.ForgetCommand.ExecuteAsync(devices.Items[1]);
        await devices.ForgetCommand.ExecuteAsync(null);
        await devices.ConnectCommand.ExecuteAsync(null);

        Assert.Empty(_runtime.Targets);
        Assert.Empty(_store.Saved);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Saved_controller_shows_connect_on_startup_with_its_saved_value(bool connectOnStartup)
    {
        var devices = Create(remembered: Saved, connectOnStartup: connectOnStartup);
        devices.StartScan();
        Advertise(Other, 0x0A, -60);

        Assert.Equal([true, false], devices.Items.Select(i => i.ShowsConnectOnStartup));
        Assert.Equal(connectOnStartup, devices.Items[0].ConnectOnStartup);
    }

    [Fact]
    public void Clearing_connect_on_startup_saves_it_at_once()
    {
        var devices = Create(remembered: Saved, rawDump: true);

        devices.Items[0].ConnectOnStartup = false;

        Assert.Equal(new AppSettings(new RememberedController(Saved, ControllerModel.ClickV2, ControllerSide.Right, "Zwift Click", ConnectOnStartup: false), RawDump: true), _store.Saved[^1]);
        Assert.Empty(_runtime.Targets);

        devices.Items[0].ConnectOnStartup = true;

        Assert.True(_store.Saved[^1].Controller!.ConnectOnStartup);
        Assert.Equal(2, _store.Saved.Count);
    }

    [Theory]
    [InlineData(ControllerLinkState.WaitingForConnect, true)]
    [InlineData(ControllerLinkState.Connecting, false)]
    [InlineData(ControllerLinkState.Ready, false)]
    [InlineData(ControllerLinkState.HandshakeFailed, false)]
    [InlineData(ControllerLinkState.Asleep, false)]
    [InlineData(ControllerLinkState.ConnectFailed, false)]
    [InlineData(ControllerLinkState.Unavailable, false)]
    public void Saved_controller_can_connect_only_while_the_app_waits(ControllerLinkState state, bool canConnect)
    {
        var devices = Create(remembered: Saved, connectOnStartup: false);
        _runtime.Target = Saved;

        _runtime.LinkState = state;
        _runtime.Changed();

        Assert.Equal(canConnect, devices.Items[0].CanConnect);
    }

    [Fact]
    public async Task Connect_on_the_saved_controller_keeps_connect_on_startup_cleared()
    {
        var devices = Create(remembered: Saved, connectOnStartup: false);
        _runtime.Target = Saved;
        _runtime.LinkState = ControllerLinkState.WaitingForConnect;
        _runtime.Changed();

        await devices.ConnectCommand.ExecuteAsync(devices.Items[0]);

        Assert.Equal([Saved], _runtime.Targets);
        Assert.Empty(_store.Saved);
        Assert.False(devices.Items[0].ConnectOnStartup);
    }

    [Fact]
    public async Task Connect_on_another_controller_saves_it_with_connect_on_startup()
    {
        var devices = Create(remembered: Saved, connectOnStartup: false);
        devices.StartScan();
        Advertise(Other, 0x0A, -60);

        await devices.ConnectCommand.ExecuteAsync(devices.Items[1]);

        Assert.Equal(new RememberedController(Other, ControllerModel.ClickV2, ControllerSide.Right, "Zwift Click", ConnectOnStartup: true), _store.Saved[^1].Controller);
        Assert.Equal([false, true], devices.Items.Select(i => i.ShowsConnectOnStartup));
        Assert.True(devices.Items[1].ConnectOnStartup);
    }

    [Fact]
    public void New_scan_clears_old_signal_strengths()
    {
        var devices = Create();
        devices.StartScan();
        Advertise(Other, 0x0A, -60);
        _time.Advance(TimeSpan.FromSeconds(30));

        devices.StartScan();

        Assert.Equal("", devices.Items[0].RssiText);
    }

    private DevicesViewModel Create(ulong? remembered = null, bool rawDump = false, bool connectOnStartup = true)
    {
        var initial = new AppSettings(remembered is { } a ? new RememberedController(a, ControllerModel.ClickV2, ControllerSide.Right, "Zwift Click", connectOnStartup) : null, rawDump);
        var settings = new SettingsService(_store, initial, new ActivityLog(new RecordingLogger()), _time);
        _devices = new DevicesViewModel(_runtime, settings, _dispatcher, _time);
        return _devices;
    }

    private void Advertise(ulong address, byte deviceType, short rssi) =>
        _runtime.FakeTransport.Advertise(FakeTransport.ZwiftAdvertisement(address, deviceType, rssi, name: null));
}
