using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Tests.Click;

public class ClickV2ButtonBitmapTests
{
    [Fact]
    public void Cleared_bits_are_pressed()
    {
        Assert.Equal(ClickV2Buttons.Y, ClickV2ButtonBitmap.ToPressed(~(ulong)ClickV2Buttons.Y & 0xFFFF_FFFF));
    }

    [Fact]
    public void Unknown_cleared_bits_are_ignored()
    {
        // Bit 0x200 belongs to no known button.
        Assert.Equal(ClickV2Buttons.None, ClickV2ButtonBitmap.ToPressed(0xFFFF_FDFF));
    }

    [Fact]
    public void Each_lists_buttons_in_bit_order()
    {
        var buttons = ClickV2ButtonBitmap.Each(ClickV2Buttons.Plus | ClickV2Buttons.A | ClickV2Buttons.Y);

        Assert.Equal([ClickV2Buttons.A, ClickV2Buttons.Y, ClickV2Buttons.Plus], buttons);
    }

    [Fact]
    public void Each_of_none_is_empty()
    {
        Assert.Empty(ClickV2ButtonBitmap.Each(ClickV2Buttons.None));
    }
}
