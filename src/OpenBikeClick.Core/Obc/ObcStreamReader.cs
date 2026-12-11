using System.Text;

namespace OpenBikeClick.Core.Obc;

/// <summary>Which side's messages a reader parses.</summary>
public enum ObcDirection
{
    /// <summary>Messages a trainer app sends to the device: haptic and App Info.</summary>
    ClientToServer,

    /// <summary>Messages the device sends to the trainer app: button state and Device Status.</summary>
    ServerToClient,
}

/// <summary>
/// Splits a TCP byte stream into OpenBikeControl messages. The protocol has no framing beyond the type byte, so
/// lengths come from each type's layout; button state is one pair, 3 bytes (design D1, D2). Incomplete bytes wait
/// for the next read. Bytes that cannot be framed are returned as <see cref="ObcUnreadable"/> and discarded.
/// </summary>
public sealed class ObcStreamReader(ObcDirection direction)
{
    private readonly List<byte> _buffer = [];

    /// <summary>Bytes received but not yet part of a complete message.</summary>
    public int Pending => _buffer.Count;

    public IReadOnlyList<ObcMessage> Read(ReadOnlySpan<byte> data)
    {
        foreach (var b in data)
        {
            _buffer.Add(b);
        }

        var messages = new List<ObcMessage>();
        while (_buffer.Count > 0)
        {
            var length = MessageLength(out var unreadableReason);
            if (unreadableReason is not null)
            {
                messages.Add(new ObcUnreadable([.. _buffer], unreadableReason));
                _buffer.Clear();
                break;
            }

            if (length is not { } complete)
            {
                break;
            }

            var bytes = _buffer.GetRange(0, complete).ToArray();
            _buffer.RemoveRange(0, complete);
            messages.Add(Decode(bytes));
        }

        return messages;
    }

    /// <summary>The length of the message at the start of the buffer, or <c>null</c> while it is incomplete.</summary>
    private int? MessageLength(out string? unreadableReason)
    {
        unreadableReason = null;
        var type = _buffer[0];
        switch (direction, type)
        {
            case (ObcDirection.ServerToClient, ObcMessageType.ButtonState):
            case (ObcDirection.ServerToClient, ObcMessageType.DeviceStatus):
                return Fixed(3);

            case (ObcDirection.ClientToServer, ObcMessageType.KeepAlive):
                return Fixed(1);

            case (ObcDirection.ClientToServer, ObcMessageType.Haptic):
                return Fixed(4);

            case (ObcDirection.ClientToServer, ObcMessageType.AppInfo):
                return AppInfoLength(out unreadableReason);

            default:
                unreadableReason = $"unknown message type 0x{type:X2}";
                return null;
        }
    }

    private int? Fixed(int length) => _buffer.Count >= length ? length : null;

    private int? AppInfoLength(out string? unreadableReason)
    {
        unreadableReason = null;
        if (_buffer.Count < 2)
        {
            return null;
        }

        if (_buffer[1] != ObcMessages.AppInfoFormatVersion)
        {
            unreadableReason = $"App Info format version 0x{_buffer[1]:X2} is not supported";
            return null;
        }

        // [04][format][idLen][id…][versionLen][version…][count][buttons…]
        var position = 2;
        for (var field = 0; field < 3; field++)
        {
            if (_buffer.Count <= position)
            {
                return null;
            }

            position += 1 + _buffer[position];
        }

        return _buffer.Count >= position ? position : null;
    }

    private static ObcMessage Decode(byte[] bytes) => bytes[0] switch
    {
        ObcMessageType.KeepAlive => new ObcKeepAlive(),
        ObcMessageType.ButtonState => new ObcButtonState(bytes[1], bytes[2]),
        ObcMessageType.DeviceStatus => new ObcDeviceStatus(bytes[1] == ObcMessages.UnknownBattery ? null : bytes[1], bytes[2] == 0x01),
        ObcMessageType.Haptic => new ObcHaptic(bytes[1], bytes[2], bytes[3]),
        _ => DecodeAppInfo(bytes),
    };

    private static ObcAppInfo DecodeAppInfo(byte[] bytes)
    {
        var position = 2;
        var appId = ReadString(bytes, ref position);
        var version = ReadString(bytes, ref position);
        var count = bytes[position++];
        return new ObcAppInfo(appId, version, bytes[position..(position + count)]);
    }

    private static string ReadString(byte[] bytes, ref int position)
    {
        var length = bytes[position++];
        var value = Encoding.UTF8.GetString(bytes, position, length);
        position += length;
        return value;
    }
}
