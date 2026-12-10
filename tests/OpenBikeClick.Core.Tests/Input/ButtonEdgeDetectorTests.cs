using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Tests.Input;

public class ButtonEdgeDetectorTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

    private readonly ButtonEdgeDetector _detector = new();

    private ButtonEdgeDetector Started()
    {
        _detector.Process(ClickV2Buttons.None, T0);
        return _detector;
    }

    [Fact]
    public void Press_then_release_gives_one_event_each_with_receive_time()
    {
        var detector = Started();
        var pressedAt = T0.AddSeconds(1);
        var releasedAt = T0.AddSeconds(1.2);

        var press = detector.Process(ClickV2Buttons.Y, pressedAt);
        var release = detector.Process(ClickV2Buttons.None, releasedAt);

        Assert.Equal([new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Press, pressedAt)], press);
        Assert.Equal([new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Release, releasedAt)], release);
    }

    [Fact]
    public void Repeated_identical_states_give_no_events()
    {
        var detector = Started();
        detector.Process(ClickV2Buttons.B, T0.AddSeconds(1));

        Assert.Empty(detector.Process(ClickV2Buttons.B, T0.AddSeconds(1.1)));
        Assert.Empty(detector.Process(ClickV2Buttons.B, T0.AddSeconds(1.2)));
    }

    [Fact]
    public void Holding_for_three_seconds_with_repeats_gives_one_press_and_one_release()
    {
        var detector = Started();
        var events = new List<ButtonEvent>();

        // The controller repeats the state every 100 ms while Y is held for 3 s.
        for (var ms = 0; ms <= 3000; ms += 100)
        {
            events.AddRange(detector.Process(ClickV2Buttons.Y, T0.AddMilliseconds(1000 + ms)));
        }

        events.AddRange(detector.Process(ClickV2Buttons.None, T0.AddSeconds(4.1)));
        events.AddRange(detector.Process(ClickV2Buttons.None, T0.AddSeconds(4.2)));

        Assert.Collection(
            events,
            e => Assert.Equal((ClickV2Buttons.Y, ButtonEventKind.Press), (e.Button, e.Kind)),
            e => Assert.Equal((ClickV2Buttons.Y, ButtonEventKind.Release), (e.Button, e.Kind)));
    }

    [Fact]
    public void One_hundred_rapid_presses_are_neither_lost_nor_duplicated()
    {
        var detector = Started();
        var events = new List<ButtonEvent>();

        for (var i = 0; i < 100; i++)
        {
            events.AddRange(detector.Process(ClickV2Buttons.B, T0.AddMilliseconds((i * 20) + 1)));
            events.AddRange(detector.Process(ClickV2Buttons.None, T0.AddMilliseconds((i * 20) + 11)));
        }

        Assert.Equal(100, events.Count(e => e is { Button: ClickV2Buttons.B, Kind: ButtonEventKind.Press }));
        Assert.Equal(100, events.Count(e => e is { Button: ClickV2Buttons.B, Kind: ButtonEventKind.Release }));
        Assert.Equal(200, events.Count);
    }

    [Fact]
    public void Two_buttons_changing_in_one_frame_each_get_an_event()
    {
        var detector = Started();

        var pressed = detector.Process(ClickV2Buttons.Y | ClickV2Buttons.B, T0.AddSeconds(1));

        Assert.Equal(
            [
                new ButtonEvent(ClickV2Buttons.B, ButtonEventKind.Press, T0.AddSeconds(1)),
                new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Press, T0.AddSeconds(1)),
            ],
            pressed);
    }

    [Fact]
    public void Release_and_press_in_one_frame_lists_the_release_first()
    {
        var detector = Started();
        detector.Process(ClickV2Buttons.Y, T0.AddSeconds(1));

        var events = detector.Process(ClickV2Buttons.B, T0.AddSeconds(2));

        Assert.Equal(
            [
                new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Release, T0.AddSeconds(2)),
                new ButtonEvent(ClickV2Buttons.B, ButtonEventKind.Press, T0.AddSeconds(2)),
            ],
            events);
    }

    [Fact]
    public void First_frame_after_start_reports_a_press()
    {
        // Regression (task 5.2 capture): the controller sends nothing until a button changes, so the
        // first message after connecting is already a press and must not be swallowed.
        Assert.Equal([new ButtonEvent(ClickV2Buttons.Y, ButtonEventKind.Press, T0)], _detector.Process(ClickV2Buttons.Y, T0));
    }

    [Fact]
    public void First_released_frame_after_start_gives_no_events()
    {
        Assert.Empty(_detector.Process(ClickV2Buttons.None, T0));
    }

    [Fact]
    public void Reset_forgets_held_buttons_so_the_next_press_is_reported()
    {
        var detector = Started();
        detector.Process(ClickV2Buttons.Y, T0.AddSeconds(1));

        detector.Reset();

        Assert.Equal(
            [new ButtonEvent(ClickV2Buttons.B, ButtonEventKind.Press, T0.AddSeconds(2))],
            detector.Process(ClickV2Buttons.B, T0.AddSeconds(2)));
        Assert.Equal(
            [new ButtonEvent(ClickV2Buttons.B, ButtonEventKind.Release, T0.AddSeconds(3))],
            detector.Process(ClickV2Buttons.None, T0.AddSeconds(3)));
    }
}
