using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>An in-memory GATT connection shaped like a right-hand Click V2.</summary>
internal sealed class FakeConnection(ulong address, List<string> log) : IControllerConnection
{
    /// <summary>A firmware-update style service that must never be written.</summary>
    public static readonly Guid FirmwareUpdateService = new("f000ffc0-0451-4000-b000-000000000000");
    public static readonly Guid FirmwareUpdateImage = new("f000ffc2-0451-4000-b000-000000000000");

    public static readonly IReadOnlyList<GattServiceInfo> ClickV2Services =
    [
        new(ClickUuids.ZwiftUuid(0x0001), [
            new(ClickUuids.Async, CharacteristicProperties.Notify),
            new(ClickUuids.SyncRx, CharacteristicProperties.Write | CharacteristicProperties.WriteWithoutResponse),
            new(ClickUuids.SyncTx, CharacteristicProperties.Indicate),
        ]),
        new(ClickUuids.BatteryService, [new(ClickUuids.BatteryLevel, CharacteristicProperties.Read | CharacteristicProperties.Notify)]),
        new(ClickUuids.DeviceInformationService, [new(ClickUuids.FirmwareRevision, CharacteristicProperties.Read)]),
        new(FirmwareUpdateService, [new(FirmwareUpdateImage, CharacteristicProperties.Write | CharacteristicProperties.WriteWithoutResponse | CharacteristicProperties.Notify)]),
    ];

    public static readonly byte[] RideOnReply = "RideOn"u8.ToArray();

    public event EventHandler<CharacteristicValue>? ValueChanged;

    public event EventHandler? Disconnected;

    public event EventHandler<TimeSpan>? ConnectionIntervalChanged;

    public TimeSpan? ConnectionInterval { get; set; } = TimeSpan.FromMilliseconds(45);

    /// <summary>What <see cref="RequestFastLink"/> returns; null makes it throw.</summary>
    public bool? FastLinkResult { get; set; } = true;

    public int FastLinkRequests { get; private set; }

    /// <summary>Service lists returned by successive discoveries; the last one repeats.</summary>
    public Queue<IReadOnlyList<GattServiceInfo>> Discoveries { get; } = new([ClickV2Services]);

    public Dictionary<Guid, byte[]> Values { get; } = new()
    {
        [ClickUuids.BatteryLevel] = [80],
        [ClickUuids.FirmwareRevision] = "1.2.0\0"u8.ToArray(),
    };

    /// <summary>Indication sent on sync TX when the first handshake write arrives; null sends nothing.</summary>
    public byte[]? HandshakeReply { get; set; } = RideOnReply;

    public bool SubscribeThrows { get; set; }

    public bool WriteThrows { get; set; }

    public List<(Guid Characteristic, byte[] Data)> Writes { get; } = [];

    public List<Guid> Subscriptions { get; } = [];

    public bool Disposed { get; private set; }

    /// <summary>When set, discovery waits for it and ignores cancellation, as a WinRT call can on a closed link.</summary>
    public TaskCompletionSource<IReadOnlyList<GattServiceInfo>>? DiscoveryGate { get; set; }

    /// <summary>Completes when discovery starts.</summary>
    public TaskCompletionSource DiscoveryStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<IReadOnlyList<GattServiceInfo>> DiscoverServicesAsync(CancellationToken cancellationToken)
    {
        log.Add($"discover {address:X}");
        DiscoveryStarted.TrySetResult();
        if (DiscoveryGate is { } gate)
        {
            return gate.Task;
        }

        return Task.FromResult(Discoveries.Count > 1 ? Discoveries.Dequeue() : Discoveries.Peek());
    }

    public Task SubscribeAsync(Guid characteristic, CancellationToken cancellationToken)
    {
        if (SubscribeThrows)
        {
            throw new InvalidOperationException("subscribe failed");
        }

        Subscriptions.Add(characteristic);
        return Task.CompletedTask;
    }

    public Task WriteAsync(Guid characteristic, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        if (WriteThrows)
        {
            throw new InvalidOperationException("write failed");
        }

        Writes.Add((characteristic, data.ToArray()));
        if (Writes.Count == 1 && HandshakeReply is { } reply)
        {
            Indicate(reply);
        }

        return Task.CompletedTask;
    }

    public Task<byte[]> ReadAsync(Guid characteristic, CancellationToken cancellationToken) =>
        Values.TryGetValue(characteristic, out var value)
            ? Task.FromResult(value)
            : throw new InvalidOperationException("read failed");

    public void Notify(params byte[] data) => ValueChanged?.Invoke(this, new CharacteristicValue(ClickUuids.Async, data, false));

    public void Indicate(params byte[] data) => ValueChanged?.Invoke(this, new CharacteristicValue(ClickUuids.SyncTx, data, true));

    public void NotifyOn(Guid characteristic, params byte[] data) => ValueChanged?.Invoke(this, new CharacteristicValue(characteristic, data, false));

    public bool RequestFastLink()
    {
        FastLinkRequests++;
        return FastLinkResult ?? throw new InvalidOperationException("request failed");
    }

    public void ChangeInterval(TimeSpan interval)
    {
        ConnectionInterval = interval;
        ConnectionIntervalChanged?.Invoke(this, interval);
    }

    public void Drop() => Disconnected?.Invoke(this, EventArgs.Empty);

    public ValueTask DisposeAsync()
    {
        log.Add($"dispose {address:X}");
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
