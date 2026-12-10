namespace OpenBikeClick.Core.Click;

/// <summary>
/// Minimal protobuf reader for the few varint fields Zwift controllers send.
/// Varint fields are returned by field number; length-delimited and fixed-size
/// fields are skipped. Groups and malformed input make the read fail.
/// </summary>
public static class ProtobufReader
{
    private const int MaxVarintBytes = 10;

    private const int WireTypeVarint = 0;
    private const int WireTypeFixed64 = 1;
    private const int WireTypeLengthDelimited = 2;
    private const int WireTypeFixed32 = 5;

    /// <summary>Reads one varint starting at <paramref name="offset"/> and advances it.</summary>
    /// <returns><c>false</c> when the data ends inside the varint or it is longer than 10 bytes.</returns>
    public static bool TryReadVarint(ReadOnlySpan<byte> data, ref int offset, out ulong value)
    {
        value = 0;
        var position = offset;

        for (var index = 0; index < MaxVarintBytes; index++)
        {
            if (position >= data.Length)
            {
                return false;
            }

            var current = data[position++];
            value |= (ulong)(current & 0x7F) << (7 * index);

            if ((current & 0x80) == 0)
            {
                offset = position;
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads a whole message and returns its varint fields by field number.</summary>
    /// <remarks>When a field number occurs more than once, the last value wins, as in protobuf.</remarks>
    /// <returns><c>false</c> when the message is malformed.</returns>
    public static bool TryReadVarintFields(ReadOnlySpan<byte> data, out IReadOnlyDictionary<int, ulong> fields)
    {
        var result = new Dictionary<int, ulong>();
        fields = result;
        var offset = 0;

        while (offset < data.Length)
        {
            if (!TryReadVarint(data, ref offset, out var key))
            {
                return false;
            }

            var fieldNumber = key >> 3;
            var wireType = (int)(key & 0x7);

            if (fieldNumber == 0 || fieldNumber > int.MaxValue)
            {
                return false;
            }

            switch (wireType)
            {
                case WireTypeVarint:
                    if (!TryReadVarint(data, ref offset, out var value))
                    {
                        return false;
                    }

                    result[(int)fieldNumber] = value;
                    break;

                case WireTypeFixed64:
                    if (!TrySkip(data, ref offset, 8))
                    {
                        return false;
                    }

                    break;

                case WireTypeLengthDelimited:
                    if (!TryReadVarint(data, ref offset, out var length) || length > int.MaxValue
                        || !TrySkip(data, ref offset, (int)length))
                    {
                        return false;
                    }

                    break;

                case WireTypeFixed32:
                    if (!TrySkip(data, ref offset, 4))
                    {
                        return false;
                    }

                    break;

                default:
                    return false;
            }
        }

        return true;
    }

    private static bool TrySkip(ReadOnlySpan<byte> data, ref int offset, int count)
    {
        if (count > data.Length - offset)
        {
            return false;
        }

        offset += count;
        return true;
    }
}
