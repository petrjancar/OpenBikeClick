using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Obc;

public sealed class ObcClientTests : IAsyncDisposable
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeObcConnector _connector = new();
    private readonly FakeServiceBrowser _browser = new();
    private readonly EventRecorder<string> _connected = new();
    private readonly EventRecorder<string> _disconnected = new();
    private readonly EventRecorder<ObcClientMessage> _messages = new();
    private readonly EventRecorder<ObcTraffic> _traffic = new();
    private readonly CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _run;
        _stop.Dispose();
    }

    [Fact]
    public async Task App_info_is_sent_first()
    {
        var server = new FakeObcConnection("server");
        _connector.Outcomes.Enqueue(server);

        Start(new ObcClientOptions { Host = "127.0.0.1", Port = 47811 });

        Assert.Equal(("127.0.0.1", 47811), await _connector.NextAttemptAsync());
        Assert.Equal("127.0.0.1:47811", await _connected.NextAsync());
        Assert.Equal(ObcMessages.AppInfo(new ObcAppInfo("obc-test-client", "1.0", [0x01, 0x02, 0x18, 0x19])), await server.NextAsync());
        Assert.True((await _traffic.NextAsync()).Outgoing);
    }

    [Fact]
    public async Task Custom_app_info_or_none_is_sent()
    {
        var server = new FakeObcConnection("server");
        _connector.Outcomes.Enqueue(server);
        var info = new ObcAppInfo("mywhoosh", "5.1", []);

        Start(new ObcClientOptions { Host = "h", AppInfo = info });

        Assert.Equal(ObcMessages.AppInfo(info), await server.NextAsync());
    }

    [Fact]
    public async Task Messages_are_reported_with_their_time_even_when_split()
    {
        var server = new FakeObcConnection("server");
        _connector.Outcomes.Enqueue(server);
        Start(new ObcClientOptions { Host = "h", AppInfo = null });
        await _connected.NextAsync();

        server.Send([0x02, 0x5A, 0x01, 0x01, 0x02]);
        server.Send([0x01]);

        Assert.Equal(new ObcClientMessage(_time.GetUtcNow(), new ObcDeviceStatus(90, true)), await _messages.NextAsync());
        Assert.Equal(new ObcClientMessage(_time.GetUtcNow(), new ObcButtonState(0x02, 1)), await _messages.NextAsync());
        Assert.False((await _traffic.NextAsync()).Outgoing);
    }

    [Fact]
    public async Task Server_closing_is_reported_and_the_client_retries_after_one_second()
    {
        var first = new FakeObcConnection("first");
        var second = new FakeObcConnection("second");
        _connector.Outcomes.Enqueue(first);
        _connector.Outcomes.Enqueue(second);
        Start(new ObcClientOptions { Host = "h" });
        await _connector.NextAttemptAsync();
        await first.NextAsync();

        first.Close();
        Assert.Equal("closed by the server", await _disconnected.NextAsync());
        var droppedAt = _time.GetUtcNow();
        await AdvanceUntilAttemptAsync(TimeSpan.FromMilliseconds(100));

        Assert.True(_time.GetUtcNow() - droppedAt >= TimeSpan.FromSeconds(1));
        Assert.NotNull(await second.NextAsync());
        await first.WhenDisposedAsync();
    }

    [Fact]
    public async Task Failed_read_is_reported()
    {
        var server = new FakeObcConnection("server");
        _connector.Outcomes.Enqueue(server);
        Start(new ObcClientOptions { Host = "h", AppInfo = null });
        await _connected.NextAsync();

        server.FailRead(new IOException("reset"));

        Assert.Equal("connection failed: reset", await _disconnected.NextAsync());
    }

    [Fact]
    public async Task Refused_connection_is_retried()
    {
        var server = new FakeObcConnection("server");
        _connector.Outcomes.Enqueue(null);
        _connector.Outcomes.Enqueue(server);
        Start(new ObcClientOptions { Host = "h", Port = 5000 });

        await _connector.NextAttemptAsync();
        Assert.Equal("cannot connect to h:5000: connection refused", await _disconnected.NextAsync());
        await AdvanceUntilAttemptAsync();

        Assert.NotNull(await server.NextAsync());
    }

    [Fact]
    public async Task Server_is_found_through_mdns()
    {
        _browser.Services.Add(Service("Other", ["10.0.0.9"], 1234));
        _browser.Services.Add(Service("OpenBikeClick", ["fe80::1", "192.168.1.54"], 47811));
        _connector.Outcomes.Enqueue(new FakeObcConnection("server"));

        Start(new ObcClientOptions { BrowseDuration = TimeSpan.FromSeconds(5) });

        Assert.Equal(("192.168.1.54", 47811), await _connector.NextAttemptAsync());
        Assert.Equal((ObcServiceInfo.ServiceType, TimeSpan.FromSeconds(5)), Assert.Single(_browser.Browses));
    }

    [Theory]
    [InlineData(new[] { "fe80::1" }, "fe80::1")]
    [InlineData(new string[0], "rider-pc.local")]
    public async Task Address_falls_back_to_ipv6_then_host_name(string[] addresses, string expected)
    {
        _browser.Services.Add(Service("Elsewhere", addresses, 47811));
        _connector.Outcomes.Enqueue(new FakeObcConnection("server"));

        Start(new ObcClientOptions());

        Assert.Equal((expected, 47811), await _connector.NextAttemptAsync());
    }

    [Fact]
    public async Task No_server_found_is_reported_and_browsed_again()
    {
        Start(new ObcClientOptions());

        Assert.Equal("no OpenBikeClick server found", await _disconnected.NextAsync());
        _browser.Services.Add(Service("OpenBikeClick", ["192.168.1.54"], 47811));
        await AdvanceUntilAttemptAsync();
    }

    [Fact]
    public async Task Without_host_or_browser_nothing_is_found()
    {
        var client = new ObcClient(_connector, browser: null, new ObcClientOptions(), _time);
        client.Disconnected += _disconnected.Handler;
        _run = client.RunAsync(_stop.Token);

        Assert.Equal("no OpenBikeClick server found", await _disconnected.NextAsync());
    }

    private static DiscoveredService Service(string name, string[] addresses, int port) =>
        new(name, "rider-pc.local", addresses, port, new Dictionary<string, string>());

    private async Task AdvanceUntilAttemptAsync(TimeSpan? step = null)
    {
        var attempt = _connector.NextAttemptAsync();
        for (var i = 0; i < 100 && !attempt.IsCompleted; i++)
        {
            _time.Advance(step ?? TimeSpan.FromSeconds(1));
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        await attempt;
    }

    private void Start(ObcClientOptions options)
    {
        var client = new ObcClient(_connector, _browser, options, _time);
        client.Connected += _connected.Handler;
        client.Disconnected += _disconnected.Handler;
        client.MessageReceived += _messages.Handler;
        client.Traffic += _traffic.Handler;
        _run = client.RunAsync(_stop.Token);
    }
}
