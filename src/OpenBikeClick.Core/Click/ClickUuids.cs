namespace OpenBikeClick.Core.Click;

/// <summary>GATT UUIDs used by Zwift controllers and the standard services they expose.</summary>
public static class ClickUuids
{
    /// <summary>Notifications with button, battery and status messages.</summary>
    public static readonly Guid Async = ZwiftUuid(0x0002);

    /// <summary>Commands written by the app (handshake, reset).</summary>
    public static readonly Guid SyncRx = ZwiftUuid(0x0003);

    /// <summary>Indications with replies to commands.</summary>
    public static readonly Guid SyncTx = ZwiftUuid(0x0004);

    public static readonly Guid BatteryService = BluetoothUuid(0x180F);
    public static readonly Guid BatteryLevel = BluetoothUuid(0x2A19);
    public static readonly Guid DeviceInformationService = BluetoothUuid(0x180A);
    public static readonly Guid FirmwareRevision = BluetoothUuid(0x2A26);

    /// <summary>Expands a 16-bit Zwift short ID to <c>0000xxxx-19ca-4651-86e5-fa29dcdd09d1</c>.</summary>
    public static Guid ZwiftUuid(ushort shortId) => new($"0000{shortId:x4}-19ca-4651-86e5-fa29dcdd09d1");

    /// <summary>Expands a 16-bit Bluetooth SIG ID to <c>0000xxxx-0000-1000-8000-00805f9b34fb</c>.</summary>
    public static Guid BluetoothUuid(ushort shortId) => new($"0000{shortId:x4}-0000-1000-8000-00805f9b34fb");
}
