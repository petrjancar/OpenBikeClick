using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Click;

public class ClickMessageDecoderTests
{
    [Fact]
    public void All_released_frame_has_no_pressed_buttons()
    {
        var message = ClickMessageDecoder.Decode(Hex.Parse("23 08 FF FF FF FF 0F"));

        Assert.Equal(new ButtonStateMessage(ClickV2Buttons.None), message);
    }

    [Theory]
    [InlineData("23 08 EF FF FF FF 0F", ClickV2Buttons.A)]
    [InlineData("23 08 DF FF FF FF 0F", ClickV2Buttons.B)]
    [InlineData("23 08 BF FF FF FF 0F", ClickV2Buttons.Y)]
    [InlineData("23 08 FF FE FF FF 0F", ClickV2Buttons.Z)]
    [InlineData("23 08 FF DF FF FF 0F", ClickV2Buttons.Plus)]
    public void Each_right_unit_button_is_decoded(string frame, ClickV2Buttons expected)
    {
        var message = ClickMessageDecoder.Decode(Hex.Parse(frame));

        Assert.Equal(new ButtonStateMessage(expected), message);
    }

    [Fact]
    public void Two_pressed_buttons_are_decoded_together()
    {
        // Y (0x40) and B (0x20) cleared: 0xFFFFFF9F
        var message = ClickMessageDecoder.Decode(Hex.Parse("23 08 9F FF FF FF 0F"));

        Assert.Equal(new ButtonStateMessage(ClickV2Buttons.Y | ClickV2Buttons.B), message);
    }

    [Fact]
    public void Battery_frame_gives_percent()
    {
        Assert.Equal(new BatteryMessage(80), ClickMessageDecoder.Decode(Hex.Parse("19 10 50")));
    }

    [Fact]
    public void Idle_frame_is_recognised()
    {
        Assert.Equal(new IdleMessage(), ClickMessageDecoder.Decode(Hex.Parse("15")));
    }

    [Fact]
    public void Vendor_status_frame_keeps_its_sub_type()
    {
        Assert.Equal(new VendorMessage(0x05), ClickMessageDecoder.Decode(Hex.Parse("FF 05 00 EA 05")));
    }

    [Fact]
    public void Unknown_opcode_is_reported_as_unknown()
    {
        Assert.Equal(new UnknownMessage(0x2A), ClickMessageDecoder.Decode(Hex.Parse("2A 01 02")));
    }

    [Theory]
    [InlineData("", "empty message")]
    [InlineData("23 08 FF FF", "button message payload is not valid protobuf")]
    [InlineData("23 10 01", "button message without bitmap field")]
    [InlineData("19 10", "battery message payload is not valid protobuf")]
    [InlineData("19 08 01", "battery message without level field")]
    [InlineData("19 10 65", "battery level 101 is above 100")]
    [InlineData("FF", "vendor message without sub-type")]
    public void Malformed_frames_are_reported_with_a_reason(string frame, string reason)
    {
        Assert.Equal(new MalformedMessage(reason), ClickMessageDecoder.Decode(Hex.Parse(frame)));
    }
}
