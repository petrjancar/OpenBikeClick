using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Presentation.Tests;

public sealed class ButtonsViewModelTests
{
    [Fact]
    public void Page_has_a_row_for_each_button_of_the_right_hand_unit_in_reading_order()
    {
        var buttons = new ButtonsViewModel();

        Assert.Equal(
            [ClickV2Buttons.Y, ClickV2Buttons.Z, ClickV2Buttons.A, ClickV2Buttons.B, ClickV2Buttons.Plus],
            buttons.Rows.Select(r => r.Button));
        Assert.Equal(["Y", "Z", "A", "B", "+"], buttons.Rows.Select(r => r.Letter));
        Assert.Same(buttons.Rows[0], buttons.Y);
        Assert.Same(buttons.Rows[1], buttons.Z);
        Assert.Same(buttons.Rows[2], buttons.A);
        Assert.Same(buttons.Rows[3], buttons.B);
        Assert.Same(buttons.Rows[4], buttons.Plus);
    }

    [Fact]
    public void Labels_show_the_fixed_assignment()
    {
        var buttons = new ButtonsViewModel();

        Assert.Equal(("Shift up", "Y · one gear per press"), (buttons.Y.Label, buttons.Y.Detail));
        Assert.Equal(("Shift down", "B · one gear per press"), (buttons.B.Label, buttons.B.Detail));
        Assert.Equal(("Steer left", "Z · while held"), (buttons.Z.Label, buttons.Z.Detail));
        Assert.Equal(("Steer right", "A · while held"), (buttons.A.Label, buttons.A.Detail));
        Assert.Equal(("No action", "+ · not used"), (buttons.Plus.Label, buttons.Plus.Detail));
    }

    [Fact]
    public void Every_row_follows_the_button_assignment()
    {
        var buttons = new ButtonsViewModel();

        foreach (var row in buttons.Rows)
        {
            var action = ButtonAssignment.ActionFor(row.Button);
            Assert.Equal(ButtonsViewModel.LabelFor(action), row.Label);
            Assert.Equal($"{row.Letter} · {ButtonsViewModel.DetailFor(action)}", row.Detail);
        }
    }

    [Fact]
    public void Labels_follow_another_assignment_without_a_change_to_the_page()
    {
        var buttons = new ButtonsViewModel(button => button == ClickV2Buttons.Plus ? ButtonAction.SteerLeft : ButtonAction.None);

        Assert.Equal(("Steer left", "+ · while held"), (buttons.Plus.Label, buttons.Plus.Detail));
        Assert.Equal(("No action", "Y · not used"), (buttons.Y.Label, buttons.Y.Detail));
    }

    [Fact]
    public void Every_action_has_a_label_and_a_detail()
    {
        foreach (var action in Enum.GetValues<ButtonAction>())
        {
            Assert.False(string.IsNullOrWhiteSpace(ButtonsViewModel.LabelFor(action)), $"{action} has no label");
            Assert.False(string.IsNullOrWhiteSpace(ButtonsViewModel.DetailFor(action)), $"{action} has no detail");
        }
    }
}
