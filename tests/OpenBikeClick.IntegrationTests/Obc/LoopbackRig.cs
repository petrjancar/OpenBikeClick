using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.IntegrationTests.Obc;

/// <summary>
/// The fake right Click V2, a real <see cref="TcpObcListener"/> on loopback with a recording advertiser, and
/// test clients connecting over TCP. Everything runs on real time.
/// </summary>
internal sealed class LoopbackRig : IAsyncDisposable
{
    public static readonly byte[] Released = Hex.Parse("23 08 FF FF FF FF 0F");
    public static readonly byte[] YPressed = Hex.Parse("23 08 BF FF FF FF 0F");
    public static readonly byte[] BPressed = Hex.Parse("23 08 DF FF FF FF 0F");
    public static readonly byte[] APressed = Hex.Parse("23 08 EF FF FF FF 0F");
    public static readonly byte[] ZPressed = Hex.Parse("23 08 FF FE FF FF 0F");
    public static readonly byte[] PlusPressed = Hex.Parse("23 08 FF DF FF FF 0F");

    private readonly FakeTransport _transport = new();
    private readonly List<RigClient> _clients = [];
    private ButtonForwarder? _forwarder;

    private LoopbackRig()
    {
        _transport.AdvertiseOnScan.Add(FakeTransport.RightClick);
        Controller = _transport.AddConnection(FakeTransport.RightClick);
        Session = new ControllerSession(_transport, TimeProvider.System);
    }

    public FakeConnection Controller { get; }

    public ControllerSession Session { get; }

    public RecordingAdvertiser Advertiser { get; } = new();

    public ObcServer Server { get; private set; } = null!;

    public ListenResult Listening { get; private set; } = null!;

    public EventRecorder<string> Warnings { get; private set; } = new();

    public EventRecorder<ObcButtonDropped> Dropped { get; private set; } = new();

    public EventRecorder<ObcClientChange> ClientConnected { get; private set; } = new();

    public EventRecorder<ObcAppInfo> AppInfos { get; private set; } = new();

    /// <summary>A connected controller and a server listening on <paramref name="preferredPort"/> (0: any free port).</summary>
    public static async Task<LoopbackRig> StartAsync(int preferredPort = 0)
    {
        var rig = new LoopbackRig();
        var result = await rig.Session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        await rig.StartServerAsync(preferredPort);
        return rig;
    }

    /// <summary>Starts a new server, as after a restart; the previous one must be stopped.</summary>
    public async Task StartServerAsync(int preferredPort)
    {
        Warnings = new EventRecorder<string>();
        Dropped = new EventRecorder<ObcButtonDropped>();
        ClientConnected = new EventRecorder<ObcClientChange>();
        AppInfos = new EventRecorder<ObcAppInfo>();
        Server = new ObcServer(new TcpObcListener(), Advertiser, new ObcServerOptions { DeviceId = "a1b2c3d4e5f6", PreferredPort = preferredPort }, TimeProvider.System);
        Server.Warning += Warnings.Handler;
        Server.ButtonDropped += Dropped.Handler;
        Server.ClientConnected += ClientConnected.Handler;
        Server.AppInfoReceived += AppInfos.Handler;
        _forwarder = new ButtonForwarder(Session, Server);
        Listening = await Server.StartAsync(TestContext.Current.CancellationToken);
    }

    public async Task StopServerAsync()
    {
        _forwarder?.Dispose();
        await Server.StopAsync();
    }

    /// <summary>Starts a test client on the server's port and waits until the server has attached it.</summary>
    public async Task<RigClient> ConnectClientAsync(ObcAppInfo? appInfo = null, TimeSpan? retryDelay = null)
    {
        var client = StartClient(appInfo, retryDelay);
        await ClientConnected.NextAsync();
        Assert.IsType<ObcDeviceStatus>(await client.NextMessageAsync());
        return client;
    }

    public RigClient StartClient(ObcAppInfo? appInfo = null, TimeSpan? retryDelay = null)
    {
        var options = new ObcClientOptions
        {
            Host = "127.0.0.1",
            Port = Listening.Port,
            AppInfo = appInfo ?? new ObcAppInfo("obc-test-client", "1.0", [ObcButtons.ShiftUp, ObcButtons.ShiftDown, ObcButtons.SteerLeft, ObcButtons.SteerRight]),
            RetryDelay = retryDelay ?? TimeSpan.FromMilliseconds(200),
        };
        var client = new RigClient(new ObcClient(new TcpObcConnector(), browser: null, options, TimeProvider.System));
        _clients.Add(client);
        return client;
    }

    /// <summary>Presses and releases a button on the fake controller.</summary>
    public void Tap(byte[] pressed)
    {
        Controller.Notify(pressed);
        Controller.Notify(Released);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
        {
            await client.DisposeAsync();
        }

        await StopServerAsync();
        await Session.DisposeAsync();
    }
}

/// <summary>A running test client and what it received.</summary>
internal sealed class RigClient : IAsyncDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly EventRecorder<ObcMessage> _messages = new();
    private readonly Task _run;

    public RigClient(ObcClient client)
    {
        client.MessageReceived += (_, received) =>
        {
            if (received.Message is ObcButtonState state)
            {
                lock (Counter)
                {
                    Counter.Add(state);
                }
            }

            _messages.Add(received.Message);
        };
        client.Connected += Connected.Handler;
        client.Disconnected += Disconnected.Handler;
        _run = Task.Run(() => client.RunAsync(_stop.Token), CancellationToken.None);
    }

    public PressPairCounter Counter { get; } = new();

    public EventRecorder<string> Connected { get; } = new();

    public EventRecorder<string> Disconnected { get; } = new();

    public Task<ObcMessage> NextMessageAsync() => _messages.NextAsync();

    /// <summary>The next message that is not a Device Status.</summary>
    public async Task<ObcButtonState> NextButtonAsync()
    {
        while (true)
        {
            if (await NextMessageAsync() is ObcButtonState state)
            {
                return state;
            }
        }
    }

    public bool TryNextMessage(out ObcMessage message) => _messages.TryNext(out message);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _run;
        _stop.Dispose();
    }
}
