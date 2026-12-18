using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Presentation;

/// <summary>One button of the right-hand Click V2 on the Buttons page: its letter, the action label and the detail line.</summary>
public sealed record ButtonRow(ClickV2Buttons Button, string Letter, string Label, string Detail);

/// <summary>
/// The Buttons page (buttons-page design D2): a row for each button of the right-hand Click V2, taken from the
/// button assignment so the page shows what a press does. The page places each row at its button, whose place
/// the hardware fixes; <see cref="Rows"/> is the order a screen reader reads them in (D5).
/// </summary>
public sealed class ButtonsViewModel
{
    public ButtonsViewModel(Func<ClickV2Buttons, ButtonAction>? assignment = null)
    {
        var actionFor = assignment ?? ButtonAssignment.ActionFor;
        ButtonRow Row(ClickV2Buttons button, string letter)
        {
            var action = actionFor(button);
            return new ButtonRow(button, letter, LabelFor(action), $"{letter} · {DetailFor(action)}");
        }

        Y = Row(ClickV2Buttons.Y, "Y");
        Z = Row(ClickV2Buttons.Z, "Z");
        A = Row(ClickV2Buttons.A, "A");
        B = Row(ClickV2Buttons.B, "B");
        Plus = Row(ClickV2Buttons.Plus, "+");
        Rows = [Y, Z, A, B, Plus];
    }

    public IReadOnlyList<ButtonRow> Rows { get; }

    public ButtonRow Y { get; }

    public ButtonRow Z { get; }

    public ButtonRow A { get; }

    public ButtonRow B { get; }

    public ButtonRow Plus { get; }

    /// <summary>The action as the label names it: the log's action name with a capital letter.</summary>
    public static string LabelFor(ButtonAction action) => action switch
    {
        ButtonAction.ShiftUp => "Shift up",
        ButtonAction.ShiftDown => "Shift down",
        ButtonAction.SteerLeft => "Steer left",
        ButtonAction.SteerRight => "Steer right",
        ButtonAction.None => "No action",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "The Buttons page has no label for this action."),
    };

    /// <summary>How the action acts, after the button's letter in the detail line.</summary>
    public static string DetailFor(ButtonAction action) => action switch
    {
        ButtonAction.ShiftUp or ButtonAction.ShiftDown => "one gear per press",
        ButtonAction.SteerLeft or ButtonAction.SteerRight => "while held",
        ButtonAction.None => "not used",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "The Buttons page has no detail for this action."),
    };
}
