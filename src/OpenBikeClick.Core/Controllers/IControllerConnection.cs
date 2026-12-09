namespace OpenBikeClick.Core.Controllers;

[Flags]
public enum CharacteristicProperties
{
    None = 0,
    Read = 1,
    Write = 2,
    WriteWithoutResponse = 4,
    Notify = 8,
    Indicate = 16,
}

public sealed record GattCharacteristicInfo(Guid Uuid, CharacteristicProperties Properties);

public sealed record GattServiceInfo(Guid Uuid, IReadOnlyList<GattCharacteristicInfo> Characteristics);

/// <summary>A value the device sent on a subscribed characteristic.</summary>
public sealed record CharacteristicValue(Guid Characteristic, byte[] Data, bool IsIndication);

/// <summary>
/// One GATT connection; implemented by a thin OS adapter. Characteristics are addressed by UUID
/// across all services. Every method throws when the operation fails.
/// </summary>
public interface IControllerConnection : IAsyncDisposable
{
    /// <summary>Raised for each notification or indication, possibly on a background thread.</summary>
    event EventHandler<CharacteristicValue>? ValueChanged;

    /// <summary>Raised once when the link drops.</summary>
    event EventHandler? Disconnected;

    /// <summary>Lists all services and characteristics, bypassing the OS cache.</summary>
    Task<IReadOnlyList<GattServiceInfo>> DiscoverServicesAsync(CancellationToken cancellationToken);

    /// <summary>Enables notifications, or indications when the characteristic only offers those.</summary>
    Task SubscribeAsync(Guid characteristic, CancellationToken cancellationToken);

    Task WriteAsync(Guid characteristic, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    Task<byte[]> ReadAsync(Guid characteristic, CancellationToken cancellationToken);
}
