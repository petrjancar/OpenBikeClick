using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Controllers;

/// <summary>A Zwift controller seen in an advertisement.</summary>
public sealed record DiscoveredController(ulong Address, ControllerIdentity Identity, short Rssi, string? LocalName, DateTimeOffset SeenAt);

/// <summary>Reports Zwift controllers found by scanning, without pairing (FR-6, FR-7).</summary>
/// <remarks>
/// The local name often arrives in a separate scan response without manufacturer data, so the last
/// name seen for each address is remembered and reported with later Zwift advertisements.
/// </remarks>
public sealed class ControllerScanner(IControllerTransport transport, TimeProvider timeProvider) : IDisposable
{
    private readonly Dictionary<ulong, string> _names = [];
    private bool _scanning;

    /// <summary>Raised for every advertisement of a Zwift controller; other devices are ignored.</summary>
    public event EventHandler<DiscoveredController>? ControllerSeen;

    /// <summary>Raised with an advertisement record for every Zwift advertisement.</summary>
    public event EventHandler<RawTrafficRecord>? RawTraffic;

    public void Start()
    {
        if (_scanning)
        {
            return;
        }

        _scanning = true;
        transport.AdvertisementReceived += OnAdvertisement;
        transport.StartScanning();
    }

    public void Stop()
    {
        if (!_scanning)
        {
            return;
        }

        _scanning = false;
        transport.StopScanning();
        transport.AdvertisementReceived -= OnAdvertisement;
    }

    public void Dispose() => Stop();

    private void OnAdvertisement(object? sender, RawAdvertisement advertisement)
    {
        var now = timeProvider.GetUtcNow();
        string? name;
        lock (_names)
        {
            if (advertisement.LocalName is { } localName)
            {
                _names[advertisement.Address] = localName;
            }

            name = _names.GetValueOrDefault(advertisement.Address);
        }

        foreach (var section in advertisement.ManufacturerData)
        {
            if (ZwiftAdvertisementClassifier.Classify(section.CompanyId, section.Data) is not { } identity)
            {
                continue;
            }

            RawTraffic?.Invoke(this, AdvertisementRecord(now, advertisement.Address, section));
            ControllerSeen?.Invoke(this, new DiscoveredController(advertisement.Address, identity, advertisement.Rssi, name, now));
        }
    }

    /// <summary>An advertisement dump record: the section with its little-endian company ID first.</summary>
    internal static RawTrafficRecord AdvertisementRecord(DateTimeOffset time, ulong address, ManufacturerSection section) =>
        new(time, RawDirection.Advertisement, BluetoothAddress.Format(address), [(byte)section.CompanyId, (byte)(section.CompanyId >> 8), .. section.Data]);
}
