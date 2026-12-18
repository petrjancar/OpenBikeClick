using System.Net;
using System.Net.Sockets;
using OpenBikeClick.Core.Obc;
using static OpenBikeClick.IntegrationTests.Obc.LoopbackRig;

namespace OpenBikeClick.IntegrationTests.Obc;

/// <summary>The OBC server end to end over loopback TCP (design D12, test scenarios 1, 2, 5 and 8).</summary>
public sealed class ObcLoopbackTests
{
    [Fact]
    public async Task Y_and_B_reach_the_client_as_press_then_release()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync();

        rig.Tap(YPressed);
        rig.Tap(BPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x01, 0), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x02, 0), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Z_and_a_reach_the_client_as_steer_left_and_right()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync();

        rig.Tap(ZPressed);
        rig.Tap(APressed);

        Assert.Equal(new ObcButtonState(0x18, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x18, 0), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x19, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x19, 0), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Plus_sends_nothing()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync();

        rig.Tap(PlusPressed);
        rig.Tap(BPressed);

        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Presses_without_a_client_are_dropped_with_no_burst_on_connect()
    {
        await using var rig = await StartAsync();

        for (var i = 0; i < 3; i++)
        {
            rig.Tap(BPressed);
        }

        for (var i = 0; i < 6; i++)
        {
            Assert.Equal("no client connected", (await rig.Dropped.NextAsync()).Reason);
        }

        var client = await rig.ConnectClientAsync();
        rig.Tap(YPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextMessageAsync());
    }

    [Fact]
    public async Task New_client_replaces_the_old_one()
    {
        await using var rig = await StartAsync();
        var first = await rig.ConnectClientAsync(retryDelay: TimeSpan.FromHours(1));

        var second = await rig.ConnectClientAsync();
        Assert.Equal("closed by the server", await first.Disconnected.NextAsync());
        rig.Tap(YPressed);

        Assert.Equal(new ObcButtonState(0x01, 1), await second.NextButtonAsync());
        Assert.False(first.TryNextMessage(out _));
    }

    [Fact]
    public async Task Hundred_rapid_b_presses_arrive_as_hundred_pairs()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync();

        for (var i = 0; i < 100; i++)
        {
            rig.Tap(BPressed);
        }

        for (var i = 0; i < 200; i++)
        {
            await client.NextButtonAsync();
        }

        lock (client.Counter)
        {
            Assert.Equal(new ButtonPairCount(0x02, 100, 0, 0), Assert.Single(client.Counter.Counts));
        }
    }

    [Fact]
    public async Task App_info_with_shift_buttons_is_accepted()
    {
        await using var rig = await StartAsync();
        var info = new ObcAppInfo("mywhoosh", "5.1.0", [0x01, 0x02, 0x10, 0x18, 0x19]);

        await rig.ConnectClientAsync(info);

        Assert.Equal(info, await rig.AppInfos.NextAsync());
        Assert.False(rig.Warnings.TryNext(out _));
    }

    [Fact]
    public async Task App_info_without_shift_buttons_warns()
    {
        await using var rig = await StartAsync();

        await rig.ConnectClientAsync(new ObcAppInfo("mywhoosh", "5.1.0", [0x10, 0x14]));

        Assert.Equal(ObcServer.NoShiftSupportWarning, await rig.Warnings.NextAsync());
    }

    [Fact]
    public async Task App_info_without_steering_warns_and_steering_is_still_sent()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync(new ObcAppInfo("mywhoosh", "5.1.0", [0x01, 0x02]));
        await rig.AppInfos.NextAsync();

        rig.Tap(APressed);

        Assert.Equal(ObcServer.NoSteeringSupportWarning, await rig.Warnings.NextAsync());
        Assert.Equal(new ObcButtonState(0x19, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x19, 0), await client.NextButtonAsync());
    }

    [Fact]
    public async Task Client_reconnects_after_a_server_restart_on_the_same_port()
    {
        await using var rig = await StartAsync();
        var client = await rig.ConnectClientAsync();
        rig.Tap(YPressed);
        await client.NextButtonAsync();
        await client.NextButtonAsync();
        var port = rig.Listening.Port;

        await rig.StopServerAsync();
        Assert.Equal("closed by the server", await client.Disconnected.NextAsync());
        await rig.StartServerAsync(port);

        Assert.Equal(port, rig.Listening.Port);
        Assert.False(rig.Listening.PreferredPortInUse);
        await rig.ClientConnected.NextAsync();
        rig.Tap(YPressed);
        Assert.Equal(new ObcButtonState(0x01, 1), await client.NextButtonAsync());
        Assert.Equal(new ObcButtonState(0x01, 0), await client.NextButtonAsync());
        lock (client.Counter)
        {
            Assert.Equal(new ButtonPairCount(0x01, 2, 0, 0), Assert.Single(client.Counter.Counts));
        }
    }

    [Fact]
    public async Task Taken_preferred_port_falls_back_to_a_free_one()
    {
        using var holder = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = true };
        holder.Bind(new IPEndPoint(IPAddress.IPv6Any, 0));
        holder.Listen();
        var taken = ((IPEndPoint)holder.LocalEndPoint!).Port;

        await using var rig = await StartAsync(taken);

        Assert.True(rig.Listening.PreferredPortInUse);
        Assert.NotEqual(taken, rig.Listening.Port);
        Assert.Equal($"Port {taken} is in use", await rig.Warnings.NextAsync());
        Assert.Equal(rig.Listening.Port, rig.Advertiser.Current!.Port);
        var client = await rig.ConnectClientAsync();
        rig.Tap(BPressed);
        Assert.Equal(new ObcButtonState(0x02, 1), await client.NextButtonAsync());
    }
}
