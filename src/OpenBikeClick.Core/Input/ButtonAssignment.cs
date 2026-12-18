using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Input;

public enum ButtonAction
{
    None,
    ShiftUp,
    ShiftDown,
}

/// <summary>The fixed button assignment of the right-hand Click V2 (docs/poc-spec.md).</summary>
public static class ButtonAssignment
{
    public static ButtonAction ActionFor(ClickV2Buttons button) => button switch
    {
        ClickV2Buttons.Y => ButtonAction.ShiftUp,
        ClickV2Buttons.B => ButtonAction.ShiftDown,
        _ => ButtonAction.None,
    };
}
