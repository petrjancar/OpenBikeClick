using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Input;

/// <summary>
/// Turns successive button states into press and release events (FR-1, FR-2, FR-5).
/// Only changes produce events: repeated identical states produce nothing, and there is no debounce.
/// </summary>
/// <remarks>
/// The first state after construction or <see cref="Reset"/> is a baseline: buttons already held
/// then produce no press, but their later release does produce a release event.
/// </remarks>
public sealed class ButtonEdgeDetector
{
    private ClickV2Buttons? _last;

    /// <summary>Forgets the last state; call it when a connection starts.</summary>
    public void Reset() => _last = null;

    /// <summary>Processes one decoded button state and returns the events it causes, releases first.</summary>
    public IReadOnlyList<ButtonEvent> Process(ClickV2Buttons pressed, DateTimeOffset receivedAt)
    {
        var previous = _last;
        _last = pressed;

        if (previous is not { } last || last == pressed)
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
