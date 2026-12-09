namespace OpenBikeClick.Core.Click;

/// <summary>Decodes Zwift Click V2 async messages: an opcode byte followed by a protobuf payload.</summary>
public static class ClickMessageDecoder
{
    public const byte ButtonStateOpcode = 0x23;
    public const byte BatteryOpcode = 0x19;
    public const byte IdleOpcode = 0x15;
    public const byte VendorOpcode = 0xFF;

    private const int ButtonBitmapField = 1;
    private const int BatteryPercentField = 2;

    public static ClickMessage Decode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return new MalformedMessage("empty message");
        }

        var payload = data[1..];

        return data[0] switch
        {
            ButtonStateOpcode => DecodeButtonState(payload),
            BatteryOpcode => DecodeBattery(payload),
            IdleOpcode => new IdleMessage(),
            VendorOpcode => payload.IsEmpty ? new MalformedMessage("vendor message without sub-type") : new VendorMessage(payload[0]),
            var opcode => new UnknownMessage(opcode),
        };
    }

    private static ClickMessage DecodeButtonState(ReadOnlySpan<byte> payload)
    {
        if (!ProtobufReader.TryReadVarintFields(payload, out var fields))
        {
            return new MalformedMessage("button message payload is not valid protobuf");
        }

        return fields.TryGetValue(ButtonBitmapField, out var bitmap)
            ? new ButtonStateMessage(ClickV2ButtonBitmap.ToPressed(bitmap))
            : new MalformedMessage("button message without bitmap field");
    }

    private static ClickMessage DecodeBattery(ReadOnlySpan<byte> payload)
    {
        if (!ProtobufReader.TryReadVarintFields(payload, out var fields))
        {
            return new MalformedMessage("battery message payload is not valid protobuf");
        }

        if (!fields.TryGetValue(BatteryPercentField, out var percent))
        {
            return new MalformedMessage("battery message without level field");
        }

        return percent <= 100
            ? new BatteryMessage((int)percent)
            : new MalformedMessage($"battery level {percent} is above 100");
    }
}
