using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Input;

public enum ShiftAction
{
    None,
    ShiftUp,
    ShiftDown,
}

/// <summary>The fixed button assignment of the right-hand Click V2 (docs/poc-spec.md).</summary>
public static class ButtonAssignment
{
    public static ShiftAction ActionFor(ClickV2Buttons button) => button switch
    {
        ClickV2Buttons.Y => ShiftAction.ShiftUp,
        ClickV2Buttons.B => ShiftAction.ShiftDown,
        _ => ShiftAction.None,
    };
}
