using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Obc;

public sealed class ButtonForwarderTests : IAsyncDisposable
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport _transport = new();
    private readonly InMemoryObcListener _listener = new();
    private readonly EventRecorder<ObcButtonSent> _sent = new();
    private readonly ControllerSession _session;
    private readonly ObcServer _server;
    private readonly ButtonForwarder _forwarder;

    public ButtonForwarderTests()
    {
        _transport.AdvertiseOnScan.Add(FakeTransport.RightClick);
        _session = new ControllerSession(_transport, _time);
        _server = new ObcServer(_listener, new RecordingAdvertiser(), new ObcServerOptions { DeviceId = "a1b2c3d4e5f6" }, _time);
        _server.ButtonSent += _sent.Handler;
        _forwarder = new ButtonForwarder(_session, _server);
    }

    public async ValueTask DisposeAsync()
    {
        _forwarder.Dispose();
        await _server.DisposeAsync();
        await _session.DisposeAsync();
    }

    [Theory]
    [InlineData(ButtonAction.ShiftUp, ObcButtons.ShiftUp)]
    [InlineData(ButtonAction.ShiftDown, ObcButtons.ShiftDown)]
    [InlineData(ButtonAction.SteerLeft, ObcButtons.SteerLeft)]
    [InlineData(ButtonAction.SteerRight, ObcButtons.SteerRight)]
    public void Actions_map_to_obc_buttons(ButtonAction action, byte button) => Assert.Equal(button, ButtonForwarder.ButtonFor(action));

    [Fact]
    public void No_action_maps_to_no_button() => Assert.Null(ButtonForwarder.ButtonFor(ButtonAction.None));

    [Fact]
    public async Task Ready_controller_is_reported_with_its_battery()
    {
        var (_, client) = await ConnectBothAsync();

        Assert.Equal("02 50 01", await NextAsync(client));
    }

    [Theory]
    [InlineData("23 08 BF FF FF FF 0F", "01 01 01", "01 01 00")]
    [InlineData("23 08 DF FF FF FF 0F", "01 02 01", "01 02 00")]
    public async Task Y_and_B_reach_the_client_as_press_then_release(string pressed, string press, string release)
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse(pressed));
        controller.Notify(Hex.Parse("23 08 FF FF FF FF 0F"));

        Assert.Equal(press, await NextAsync(client));
        Assert.Equal(release, await NextAsync(client));
    }

    [Theory]
    [InlineData("23 08 FF FE FF FF 0F", "01 18 01", "01 18 00")]
    [InlineData("23 08 EF FF FF FF 0F", "01 19 01", "01 19 00")]
    public async Task Z_and_a_steer_left_and_right(string pressed, string press, string release)
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse(pressed));
        controller.Notify(Hex.Parse("23 08 FF FF FF FF 0F"));

        Assert.Equal(press, await NextAsync(client));
        Assert.Equal(release, await NextAsync(client));
    }

    [Fact]
    public async Task Held_z_sends_one_press_and_one_release()
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse("23 08 FF FE FF FF 0F"));
        for (var i = 0; i < 30; i++)
        {
            _time.Advance(TimeSpan.FromMilliseconds(100));
            controller.Notify(Hex.Parse("23 08 FF FE FF FF 0F"));
        }

        controller.Notify(Hex.Parse("23 08 FF FF FF FF 0F"));
        controller.Notify(Hex.Parse("23 08 DF FF FF FF 0F"));

        Assert.Equal("01 18 01", await NextAsync(client));
        Assert.Equal("01 18 00", await NextAsync(client));
        Assert.Equal("01 02 01", await NextAsync(client));
    }

    [Fact]
    public async Task Plus_sends_nothing()
    {
        const string pressed = "23 08 FF DF FF FF 0F";
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse(pressed));
        controller.Notify(Hex.Parse("23 08 FF FF FF FF 0F"));
        controller.Notify(Hex.Parse("23 08 DF FF FF FF 0F"));

        Assert.Equal("01 02 01", await NextAsync(client));
    }

    [Fact]
    public async Task Latency_is_measured_from_the_notification()
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse("23 08 BF FF FF FF 0F"));
        await NextAsync(client);

        Assert.Equal(TimeSpan.Zero, (await _sent.NextAsync()).Latency);
    }

    [Fact]
    public async Task Controller_drop_sends_status_not_connected()
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Drop();

        Assert.Equal("02 50 00", await NextAsync(client));
    }

    [Fact]
    public async Task Battery_change_sends_the_new_value()
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);

        controller.Notify(Hex.Parse("19 10 4B"));

        Assert.Equal("02 4B 01", await NextAsync(client));
    }

    [Fact]
    public async Task Disposed_forwarder_sends_nothing_more()
    {
        var (controller, client) = await ConnectBothAsync();
        await NextAsync(client);
        _forwarder.Dispose();

        controller.Notify(Hex.Parse("23 08 BF FF FF FF 0F"));
        controller.Drop();
        _server.SetControllerStatus(10, connected: true);

        Assert.Equal("02 0A 01", await NextAsync(client));
    }

    private static async Task<string> NextAsync(FakeObcConnection client) =>
        Convert.ToHexString(await client.NextAsync()).Chunk(2).Select(c => new string(c)).Aggregate((a, b) => a + " " + b);

    private async Task<(FakeConnection Controller, FakeObcConnection Client)> ConnectBothAsync()
    {
        var controller = _transport.AddConnection(FakeTransport.RightClick);
        await _server.StartAsync(TestContext.Current.CancellationToken);
        var result = await _session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        var client = _listener.Connect();
        return (controller, client);
    }
}
