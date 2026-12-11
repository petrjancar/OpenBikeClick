namespace OpenBikeClick.Core.Obc;

/// <summary>What the OBC server advertises over mDNS (FR-14, design D6).</summary>
public static class ObcServiceInfo
{
    public const string ServiceType = "_openbikecontrol._tcp";
    public const string Name = "OpenBikeClick";
    public const string ProtocolVersion = "1";

    /// <summary>The OpenBikeControl service UUID (BLE.md), listed in the <c>service-uuids</c> TXT record.</summary>
    public const string ServiceUuid = "d273f680-d548-419d-b9d1-fa0472345229";
    public const string Manufacturer = "OpenBikeClick";
    public const string Model = "Zwift Click V2";
    public const int DefaultPreferredPort = 47811;

    public static ServiceAdvertisement Advertisement(int port, string deviceId) => new(
        Name,
        ServiceType,
        port,
        [
            new("version", ProtocolVersion),
            new("id", deviceId),
            new("name", Name),
            new("service-uuids", ServiceUuid),
            new("manufacturer", Manufacturer),
            new("model", Model),
        ]);
}
