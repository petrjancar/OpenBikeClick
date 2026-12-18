using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Tests.Input;

public class ButtonAssignmentTests
{
    [Theory]
    [InlineData(ClickV2Buttons.Y, ButtonAction.ShiftUp)]
    [InlineData(ClickV2Buttons.B, ButtonAction.ShiftDown)]
    [InlineData(ClickV2Buttons.Z, ButtonAction.SteerLeft)]
    [InlineData(ClickV2Buttons.A, ButtonAction.SteerRight)]
    [InlineData(ClickV2Buttons.Plus, ButtonAction.None)]
    public void Right_unit_buttons_have_the_fixed_assignment(ClickV2Buttons button, ButtonAction expected)
    {
        Assert.Equal(expected, ButtonAssignment.ActionFor(button));
    }

    [Fact]
    public void Left_unit_buttons_have_no_action()
    {
        Assert.All(ClickV2ButtonBitmap.Each(ClickV2Buttons.LeftUnit), button => Assert.Equal(ButtonAction.None, ButtonAssignment.ActionFor(button)));
    }
}
