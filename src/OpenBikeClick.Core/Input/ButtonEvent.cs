using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Input;

public enum ButtonEventKind
{
    Press,
    Release,
}

/// <summary>One button changing state, with the time the message that reported it was received.</summary>
public sealed record ButtonEvent(ClickV2Buttons Button, ButtonEventKind Kind, DateTimeOffset ReceivedAt);
