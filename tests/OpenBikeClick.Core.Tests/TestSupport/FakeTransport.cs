using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>An in-memory transport: advertisements are raised by the test, connections are prepared fakes.</summary>
internal sealed class FakeTransport : IControllerTransport
{
    public const ulong RightClick = 0xC1_00_00_00_00_01;
    public const ulong LeftClick = 0xC1_00_00_00_00_02;

    private readonly Dictionary<ulong, Queue<FakeConnection>> _connections = [];
    private readonly ScanCounter _scans = new();

    public event EventHandler<RawAdvertisement>? AdvertisementReceived;

    /// <summary>Calls on the transport and its connections, in order.</summary>
    public List<string> Log { get; } = [];

    /// <summary>Whether any caller holds a scan, counted like the WinRT transport (design D3).</summary>
    public bool Scanning => _scans.Active;

    /// <summary>Addresses that advertise as soon as scanning starts.</summary>
    public HashSet<ulong> AdvertiseOnScan { get; } = [];

    public bool ConnectThrows { get; set; }

    public static RawAdvertisement ZwiftAdvertisement(ulong address, byte deviceType, short rssi = -60, string? name = "Zwift Click") =>
        new(address, rssi, name, [new ManufacturerSection(0x094A, [deviceType, 0x11, 0x22])]);

    public FakeConnection AddConnection(ulong address)
    {
        var connection = new FakeConnection(address, Log);
        if (!_connections.TryGetValue(address, out var queue))
        {
            _connections[address] = queue = new Queue<FakeConnection>();
        }

        queue.Enqueue(connection);
        return connection;
    }

    public void Advertise(RawAdvertisement advertisement) => AdvertisementReceived?.Invoke(this, advertisement);

    public void StartScanning()
    {
        Log.Add("scan start");
        _scans.Acquire();
        foreach (var address in AdvertiseOnScan)
        {
            Advertise(ZwiftAdvertisement(address, 0x0A));
        }
    }

    public void StopScanning()
    {
        Log.Add("scan stop");
        _scans.Release();
    }

    public Task<IControllerConnection> ConnectAsync(ulong address, CancellationToken cancellationToken)
    {
        Log.Add($"connect {address:X}");
        if (ConnectThrows || !_connections.TryGetValue(address, out var queue) || queue.Count == 0)
        {
            throw new InvalidOperationException("unreachable");
        }

        return Task.FromResult<IControllerConnection>(queue.Dequeue());
    }
}
