using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Tests.Click;

public class ProtobufReaderTests
{
    [Theory]
    [InlineData(new byte[] { 0x00 }, 0UL)]
    [InlineData(new byte[] { 0x50 }, 80UL)]
    [InlineData(new byte[] { 0x96, 0x01 }, 150UL)]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x0F }, 0xFFFF_FFFFUL)]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01 }, ulong.MaxValue)]
    public void Reads_varints(byte[] data, ulong expected)
    {
        var offset = 0;

        Assert.True(ProtobufReader.TryReadVarint(data, ref offset, out var value));
        Assert.Equal(expected, value);
        Assert.Equal(data.Length, offset);
    }

    [Fact]
    public void Reads_varint_from_the_given_offset()
    {
        byte[] data = [0xAA, 0x96, 0x01, 0xBB];
        var offset = 1;

        Assert.True(ProtobufReader.TryReadVarint(data, ref offset, out var value));
        Assert.Equal(150UL, value);
        Assert.Equal(3, offset);
    }

    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 0x96 })]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01 })]
    public void Rejects_truncated_or_too_long_varints(byte[] data)
    {
        var offset = 0;

        Assert.False(ProtobufReader.TryReadVarint(data, ref offset, out _));
        Assert.Equal(0, offset);
    }

    [Fact]
    public void Reads_varint_fields_by_number()
    {
        // field 1 = 0xFFFFFFFF, field 2 = 80
        byte[] data = [0x08, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F, 0x10, 0x50];

        Assert.True(ProtobufReader.TryReadVarintFields(data, out var fields));
        Assert.Equal(0xFFFF_FFFFUL, fields[1]);
        Assert.Equal(80UL, fields[2]);
        Assert.Equal(2, fields.Count);
    }

    [Fact]
    public void Empty_message_has_no_fields()
    {
        Assert.True(ProtobufReader.TryReadVarintFields([], out var fields));
        Assert.Empty(fields);
    }

    [Fact]
    public void Last_occurrence_of_a_field_wins()
    {
        byte[] data = [0x08, 0x01, 0x08, 0x02];

        Assert.True(ProtobufReader.TryReadVarintFields(data, out var fields));
        Assert.Equal(2UL, fields[1]);
    }

    [Fact]
    public void Skips_unknown_length_delimited_and_fixed_fields()
    {
        byte[] data =
        [
            0x1A, 0x02, 0xAB, 0xCD,                         // field 3, length-delimited, 2 bytes
            0x21, 1, 2, 3, 4, 5, 6, 7, 8,                   // field 4, fixed64
            0x2D, 1, 2, 3, 4,                               // field 5, fixed32
            0x08, 0x07,                                     // field 1, varint 7
        ];

        Assert.True(ProtobufReader.TryReadVarintFields(data, out var fields));
        Assert.Equal(7UL, Assert.Single(fields).Value);
    }

    [Theory]
    [InlineData(new byte[] { 0x08 })]                            // key without value
    [InlineData(new byte[] { 0x08, 0x96 })]                      // truncated value
    [InlineData(new byte[] { 0x96 })]                            // truncated key
    [InlineData(new byte[] { 0x1A, 0x05, 0x01 })]                // length beyond the end
    [InlineData(new byte[] { 0x1A })]                            // missing length
    [InlineData(new byte[] { 0x21, 0x01, 0x02 })]                // fixed64 cut short
    [InlineData(new byte[] { 0x2D, 0x01 })]                      // fixed32 cut short
    [InlineData(new byte[] { 0x0B })]                            // group start (wire type 3)
    [InlineData(new byte[] { 0x0E })]                            // wire type 6
    [InlineData(new byte[] { 0x00, 0x01 })]                      // field number 0
    [InlineData(new byte[] { 0xF8, 0xFF, 0xFF, 0xFF, 0xFF, 0x01, 0x00 })]   // field number above int.MaxValue
    [InlineData(new byte[] { 0x1A, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F })]         // length above int.MaxValue
    public void Rejects_malformed_messages(byte[] data)
    {
        Assert.False(ProtobufReader.TryReadVarintFields(data, out _));
    }
}
