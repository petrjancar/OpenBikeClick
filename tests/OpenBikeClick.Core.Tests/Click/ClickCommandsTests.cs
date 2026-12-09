using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Click;

public class ClickCommandsTests
{
    [Fact]
    public void Default_handshake_is_ride_on_with_02_03()
    {
        var command = Assert.Single(ClickCommands.Handshake(HandshakeVariant.Default));

        Assert.Equal(Hex.Parse("52 69 64 65 4F 6E 02 03"), command.Bytes.ToArray());
        Assert.Equal("handshake", command.ToString());
    }

    [Fact]
    public void Plain_handshake_is_ride_on_alone()
    {
        Assert.Equal("RideOn"u8.ToArray(), Assert.Single(ClickCommands.Handshake(HandshakeVariant.Plain)).Bytes.ToArray());
    }

    [Fact]
    public void Extended_handshake_adds_two_steps()
    {
        var commands = ClickCommands.Handshake(HandshakeVariant.Extended);

        Assert.Equal(
            [Hex.Parse("52 69 64 65 4F 6E 02 03"), Hex.Parse("00 08 00"), Hex.Parse("00 08 10")],
            commands.Select(c => c.Bytes.ToArray()));
    }

    [Fact]
    public void Unknown_variant_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ClickCommands.Handshake((HandshakeVariant)9));
    }

    [Fact]
    public void Reset_is_a_single_0x18()
    {
        Assert.Equal([0x18], ClickCommands.Reset.Bytes.ToArray());
    }

    [Theory]
    [InlineData("52 69 64 65 4F 6E", true)]
    [InlineData("52 69 64 65 4F 6E 01 02", true)]
    [InlineData("52 69 64 65", false)]
    [InlineData("FF 03 00", false)]
    public void Handshake_reply_starts_with_ride_on(string hex, bool expected)
    {
        Assert.Equal(expected, ClickCommands.IsHandshakeReply(Hex.Parse(hex)));
    }
}
