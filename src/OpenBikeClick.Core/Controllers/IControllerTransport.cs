namespace OpenBikeClick.Core.Controllers;

/// <summary>One manufacturer-specific data section of an advertisement.</summary>
/// <param name="Data">The section's data without the company identifier.</param>
public sealed record ManufacturerSection(ushort CompanyId, byte[] Data);

/// <summary>An advertisement as the Bluetooth stack reported it, before any interpretation.</summary>
public sealed record RawAdvertisement(ulong Address, short Rssi, string? LocalName, IReadOnlyList<ManufacturerSection> ManufacturerData);

/// <summary>Bluetooth LE scanning and connecting; implemented by a thin OS adapter.</summary>
public interface IControllerTransport
{
    /// <summary>Raised for every advertisement while scanning, possibly on a background thread.</summary>
    event EventHandler<RawAdvertisement>? AdvertisementReceived;

    /// <summary>Starts scanning for this caller. Calls are counted: scanning runs while any caller holds a scan.</summary>
    void StartScanning();

    /// <summary>Ends this caller's scan; scanning stops when the last caller has stopped.</summary>
    void StopScanning();

    /// <summary>Opens a connection to the device; throws when the device cannot be reached.</summary>
    Task<IControllerConnection> ConnectAsync(ulong address, CancellationToken cancellationToken);
}
