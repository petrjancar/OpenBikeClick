using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Obc;

public class ObcMessagesTests
{
    [Theory]
    [InlineData(ObcButtons.ShiftUp, true, "01 01 01")]
    [InlineData(ObcButtons.ShiftUp, false, "01 01 00")]
    [InlineData(ObcButtons.ShiftDown, true, "01 02 01")]
    [InlineData(ObcButtons.ShiftDown, false, "01 02 00")]
    public void Button_state_carries_one_button(byte button, bool pressed, string expected)
    {
        Assert.Equal(Hex.Parse(expected), ObcMessages.ButtonState(button, pressed));
    }

    [Theory]
    [InlineData(90, true, "02 5A 01")]
    [InlineData(0, false, "02 00 00")]
    [InlineData(100, true, "02 64 01")]
    [InlineData(null, false, "02 FF 00")]
    [InlineData(101, true, "02 FF 01")]
    [InlineData(-1, true, "02 FF 01")]
    public void Device_status_sends_unknown_battery_as_ff(int? battery, bool connected, string expected)
    {
        Assert.Equal(Hex.Parse(expected), ObcMessages.DeviceStatus(battery, connected));
    }

    [Fact]
    public void App_info_matches_the_protocol_example()
    {
        var info = new ObcAppInfo("zwift", "1.52.0", [0x01, 0x02, 0x10, 0x14]);

        Assert.Equal(Hex.Parse("04 01 05 7A 77 69 66 74 06 31 2E 35 32 2E 30 04 01 02 10 14"), ObcMessages.AppInfo(info));
    }

    [Fact]
    public void App_info_with_empty_strings_and_no_buttons()
    {
        Assert.Equal(Hex.Parse("04 01 00 00 00"), ObcMessages.AppInfo(new ObcAppInfo(string.Empty, string.Empty, [])));
    }

    [Fact]
    public void App_info_length_counts_utf8_bytes()
    {
        var bytes = ObcMessages.AppInfo(new ObcAppInfo("č", "1", []));

        Assert.Equal(Hex.Parse("04 01 02 C4 8D 01 31 00"), bytes);
    }

    [Fact]
    public void App_info_rejects_strings_over_255_bytes()
    {
        Assert.Throws<ArgumentException>(() => ObcMessages.AppInfo(new ObcAppInfo(new string('a', 256), "1", [])));
        Assert.Throws<ArgumentException>(() => ObcMessages.AppInfo(new ObcAppInfo("a", new string('1', 256), [])));
    }

    [Fact]
    public void App_info_rejects_more_than_255_buttons()
    {
        Assert.Throws<ArgumentException>(() => ObcMessages.AppInfo(new ObcAppInfo("a", "1", new byte[256])));
    }

    [Fact]
    public void App_info_rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => ObcMessages.AppInfo(null!));
    }

    [Theory]
    [InlineData(new byte[0], true)]
    [InlineData(new byte[] { 0x01, 0x02 }, true)]
    [InlineData(new byte[] { 0x02, 0x01, 0x10 }, true)]
    [InlineData(new byte[] { 0x01, 0x10 }, false)]
    [InlineData(new byte[] { 0x02 }, false)]
    [InlineData(new byte[] { 0x10, 0x14 }, false)]
    public void Shift_support_needs_both_buttons_or_an_empty_list(byte[] buttons, bool supportsShifting)
    {
        var info = new ObcAppInfo("app", "1", buttons);

        Assert.Equal(supportsShifting, info.SupportsShifting);
        Assert.Equal(buttons.Length == 0, info.SupportsAllButtons);
    }

    [Theory]
    [InlineData(new byte[0], true)]
    [InlineData(new byte[] { 0x18, 0x19 }, true)]
    [InlineData(new byte[] { 0x01, 0x02, 0x19, 0x18 }, true)]
    [InlineData(new byte[] { 0x01, 0x02, 0x18 }, false)]
    [InlineData(new byte[] { 0x19 }, false)]
    [InlineData(new byte[] { 0x01, 0x02 }, false)]
    public void Steering_support_needs_both_buttons_or_an_empty_list(byte[] buttons, bool supportsSteering)
    {
        Assert.Equal(supportsSteering, new ObcAppInfo("app", "1", buttons).SupportsSteering);
    }

    [Fact]
    public void App_infos_compare_by_content()
    {
        var first = new ObcAppInfo("app", "1", [0x01, 0x02]);
        var second = new ObcAppInfo("app", "1", new List<byte> { 0x01, 0x02 });

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, new ObcAppInfo("app", "1", [0x01]));
        Assert.NotEqual(first, new ObcAppInfo("other", "1", [0x01, 0x02]));
        Assert.False(first.Equals(null));
    }

    [Theory]
    [InlineData(0x01, true, false)]
    [InlineData(0x00, false, true)]
    [InlineData(0x80, false, false)]
    public void Button_state_value_meaning(byte value, bool pressed, bool released)
    {
        var state = new ObcButtonState(ObcButtons.ShiftUp, value);

        Assert.Equal(pressed, state.IsPressed);
        Assert.Equal(released, state.IsReleased);
    }
}
