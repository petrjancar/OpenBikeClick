namespace OpenBikeClick.Core.Obc;

/// <summary>OpenBikeControl button IDs used by this app.</summary>
public static class ObcButtons
{
    public const byte ShiftUp = 0x01;
    public const byte ShiftDown = 0x02;
}

/// <summary>OpenBikeControl message type bytes.</summary>
public static class ObcMessageType
{
    public const byte ButtonState = 0x01;
    public const byte DeviceStatus = 0x02;
    public const byte Haptic = 0x03;
    public const byte AppInfo = 0x04;
}
