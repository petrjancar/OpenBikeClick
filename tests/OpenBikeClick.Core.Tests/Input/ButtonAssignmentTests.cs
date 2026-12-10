using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Tests.Input;

public class ButtonAssignmentTests
{
    [Theory]
    [InlineData(ClickV2Buttons.Y, ShiftAction.ShiftUp)]
    [InlineData(ClickV2Buttons.B, ShiftAction.ShiftDown)]
    [InlineData(ClickV2Buttons.A, ShiftAction.None)]
    [InlineData(ClickV2Buttons.Z, ShiftAction.None)]
    [InlineData(ClickV2Buttons.Plus, ShiftAction.None)]
    public void Right_unit_buttons_have_the_fixed_assignment(ClickV2Buttons button, ShiftAction expected)
    {
        Assert.Equal(expected, ButtonAssignment.ActionFor(button));
    }

    [Fact]
    public void Left_unit_buttons_have_no_action()
    {
        Assert.All(ClickV2ButtonBitmap.Each(ClickV2Buttons.LeftUnit), button => Assert.Equal(ShiftAction.None, ButtonAssignment.ActionFor(button)));
    }
}
