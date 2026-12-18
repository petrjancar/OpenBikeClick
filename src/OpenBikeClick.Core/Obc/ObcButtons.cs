namespace OpenBikeClick.Core.Obc;

/// <summary>OpenBikeControl button IDs used by this app.</summary>
public static class ObcButtons
{
    public const byte ShiftUp = 0x01;
    public const byte ShiftDown = 0x02;
    public const byte SteerLeft = 0x18;
    public const byte SteerRight = 0x19;
}

/// <summary>OpenBikeControl message type bytes.</summary>
public static class ObcMessageType
{
    /// <summary>
    /// A single byte a client sends to keep the connection alive. Not in the OBC protocol document; MyWhoosh 5.7.0
    /// sends it every 4 s (winui-app task 9.5).
    /// </summary>
    public const byte KeepAlive = 0x00;
    public const byte ButtonState = 0x01;
    public const byte DeviceStatus = 0x02;
    public const byte Haptic = 0x03;
    public const byte AppInfo = 0x04;
}
