using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.Controllers;

public class BluetoothAddressTests
{
    [Fact]
    public void Formats_six_upper_case_octets()
    {
        Assert.Equal("C1:02:AB:0D:EE:0F", BluetoothAddress.Format(0xC102_AB0D_EE0F));
        Assert.Equal("00:00:00:00:00:00", BluetoothAddress.Format(0));
    }

    [Fact]
    public void Rejects_addresses_above_48_bits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BluetoothAddress.Format(0x1_0000_0000_0000));
    }

    [Theory]
    [InlineData("C1:02:AB:0D:EE:0F")]
    [InlineData("c1-02-ab-0d-ee-0f")]
    public void Parses_colon_and_dash_separated_addresses(string text)
    {
        Assert.True(BluetoothAddress.TryParse(text, out var address));
        Assert.Equal(0xC102_AB0D_EE0FUL, address);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C1:02:AB:0D:EE")]
    [InlineData("C1:02:AB:0D:EE:0F:11")]
    [InlineData("C1:02:AB:0D:EE:0G")]
    [InlineData("C1:02:AB:0D:EE:F")]
    public void Rejects_malformed_addresses(string? text)
    {
        Assert.False(BluetoothAddress.TryParse(text, out var address));
        Assert.Equal(0UL, address);
    }
}
