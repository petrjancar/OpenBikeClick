namespace OpenBikeClick.Core.Click;

/// <summary>Buttons of the Zwift Click V2, as bits of the button-state bitmap.</summary>
/// <remarks>The controller sends the bitmap active-low: a cleared bit means pressed.</remarks>
[Flags]
public enum ClickV2Buttons : uint
{
    None = 0,

    // Left-hand unit
    Left = 0x0001,
    Up = 0x0002,
    Right = 0x0004,
    Down = 0x0008,
    Minus = 0x0100,

    // Right-hand unit
    A = 0x0010,
    B = 0x0020,
    Y = 0x0040,
    Z = 0x0080,
    Plus = 0x1000,

    RightUnit = A | B | Y | Z | Plus,
    LeftUnit = Left | Up | Right | Down | Minus,
    All = RightUnit | LeftUnit,
}

public static class ClickV2ButtonBitmap
{
    /// <summary>Converts an active-low bitmap into the set of known buttons that are pressed.</summary>
    /// <remarks>Bits that belong to no known button are ignored.</remarks>
    public static ClickV2Buttons ToPressed(ulong bitmap) => (ClickV2Buttons)(~(uint)bitmap) & ClickV2Buttons.All;

    /// <summary>Lists the individual buttons in a set, in ascending bit order.</summary>
    public static IEnumerable<ClickV2Buttons> Each(ClickV2Buttons buttons)
    {
        for (var bit = 1u; bit != 0 && bit <= (uint)ClickV2Buttons.All; bit <<= 1)
        {
            if (((uint)buttons & bit) != 0)
            {
                yield return (ClickV2Buttons)bit;
            }
        }
    }
}
