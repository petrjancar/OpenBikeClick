using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Input;

/// <summary>
/// Turns successive button states into press and release events (FR-1, FR-2, FR-5).
/// Only changes produce events: repeated identical states produce nothing, and there is no debounce.
/// </summary>
/// <remarks>
/// It starts, and restarts after <see cref="Reset"/>, from "all released": the controller sends nothing
/// until a button changes, so the first message after connecting is already a press (task 5.2 capture).
/// </remarks>
public sealed class ButtonEdgeDetector
{
    private ClickV2Buttons _last = ClickV2Buttons.None;

    /// <summary>Forgets held buttons; call it when a connection starts.</summary>
    public void Reset() => _last = ClickV2Buttons.None;

    /// <summary>Processes one decoded button state and returns the events it causes, releases first.</summary>
    public IReadOnlyList<ButtonEvent> Process(ClickV2Buttons pressed, DateTimeOffset receivedAt)
    {
        var last = _last;
        _last = pressed;

        if (last == pressed)
        {
            return [];
        }

        var events = new List<ButtonEvent>();

        foreach (var button in ClickV2ButtonBitmap.Each(last & ~pressed))
        {
            events.Add(new ButtonEvent(button, ButtonEventKind.Release, receivedAt));
        }

        foreach (var button in ClickV2ButtonBitmap.Each(pressed & ~last))
        {
            events.Add(new ButtonEvent(button, ButtonEventKind.Press, receivedAt));
        }

        return events;
    }
}
