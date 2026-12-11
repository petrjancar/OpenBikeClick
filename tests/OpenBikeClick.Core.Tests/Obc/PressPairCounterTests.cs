using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Tests.Obc;

public class PressPairCounterTests
{
    private readonly PressPairCounter _counter = new();

    [Fact]
    public void Hundred_presses_and_releases_are_hundred_pairs()
    {
        for (var i = 0; i < 100; i++)
        {
            _counter.Add(new ObcButtonState(ObcButtons.ShiftDown, 1));
            _counter.Add(new ObcButtonState(ObcButtons.ShiftDown, 0));
        }

        var count = Assert.Single(_counter.Counts);
        Assert.Equal(new ButtonPairCount(ObcButtons.ShiftDown, 100, 0, 0), count);
        Assert.Equal(0, count.Anomalies);
    }

    [Fact]
    public void Buttons_are_counted_apart_in_button_order()
    {
        _counter.Add(new ObcButtonState(ObcButtons.ShiftDown, 1));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 1));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftDown, 0));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 0));

        Assert.Equal(
            [new ButtonPairCount(ObcButtons.ShiftUp, 1, 0, 0), new ButtonPairCount(ObcButtons.ShiftDown, 1, 0, 0)],
            _counter.Counts);
    }

    [Fact]
    public void Press_while_pressed_is_a_press_without_release()
    {
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 1));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 1));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 0));

        var count = Assert.Single(_counter.Counts);
        Assert.Equal(new ButtonPairCount(ObcButtons.ShiftUp, 1, 1, 0), count);
        Assert.Equal(1, count.Anomalies);
    }

    [Fact]
    public void Release_without_press_is_counted()
    {
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 0));

        Assert.Equal(new ButtonPairCount(ObcButtons.ShiftUp, 0, 0, 1), Assert.Single(_counter.Counts));
    }

    [Fact]
    public void Press_open_when_the_connection_ends_has_no_release()
    {
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 1));
        _counter.ConnectionEnded();
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 1));
        _counter.Add(new ObcButtonState(ObcButtons.ShiftUp, 0));
        _counter.ConnectionEnded();

        Assert.Equal(new ButtonPairCount(ObcButtons.ShiftUp, 1, 1, 0), Assert.Single(_counter.Counts));
    }

    [Fact]
    public void Nothing_counted_is_an_empty_list() => Assert.Empty(_counter.Counts);
}
