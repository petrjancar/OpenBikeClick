using System.Text;

namespace OpenBikeClick.Core.Obc;

/// <summary>Encodes OpenBikeControl messages (docs: openbikecontrol-protocol PROTOCOL.md, MDNS.md).</summary>
public static class ObcMessages
{
    public const byte AppInfoFormatVersion = 0x01;
    public const byte UnknownBattery = 0xFF;

    /// <summary>Button state with exactly one button, so the message is always 3 bytes (design D1).</summary>
    public static byte[] ButtonState(byte button, bool pressed) =>
        [ObcMessageType.ButtonState, button, pressed ? (byte)0x01 : (byte)0x00];

    /// <summary>Device Status; a battery outside 0–100 or <c>null</c> is sent as <c>0xFF</c>.</summary>
    public static byte[] DeviceStatus(int? batteryPercent, bool connected) =>
    [
        ObcMessageType.DeviceStatus,
        batteryPercent is >= 0 and <= 100 ? (byte)batteryPercent.Value : UnknownBattery,
        connected ? (byte)0x01 : (byte)0x00,
    ];

    public static byte[] AppInfo(ObcAppInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        var appId = Utf8(info.AppId, nameof(info.AppId));
        var version = Utf8(info.AppVersion, nameof(info.AppVersion));
        if (info.Buttons.Count > byte.MaxValue)
        {
            throw new ArgumentException("App Info lists more than 255 buttons.", nameof(info));
        }

        var message = new List<byte>(5 + appId.Length + version.Length + info.Buttons.Count)
        {
            ObcMessageType.AppInfo,
            AppInfoFormatVersion,
            (byte)appId.Length,
        };
        message.AddRange(appId);
        message.Add((byte)version.Length);
        message.AddRange(version);
        message.Add((byte)info.Buttons.Count);
        message.AddRange(info.Buttons);
        return [.. message];
    }

    private static byte[] Utf8(string value, string name)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        return bytes.Length <= byte.MaxValue
            ? bytes
            : throw new ArgumentException($"{name} is longer than 255 bytes in UTF-8.", name);
    }
}
