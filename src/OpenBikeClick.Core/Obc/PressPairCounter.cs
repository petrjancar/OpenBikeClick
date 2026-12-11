namespace OpenBikeClick.Core.Obc;

/// <summary>Press/release pairs of one button, and the messages that did not pair up.</summary>
public sealed record ButtonPairCount(byte Button, int Pairs, int PressesWithoutRelease, int ReleasesWithoutPress)
{
    public int Anomalies => PressesWithoutRelease + ReleasesWithoutPress;
}

/// <summary>
/// Counts press/release pairs per button for the test client (AC-4). A press while the button is already
/// pressed, and a press still open when the connection ends, count as presses without a release (design D10).
/// </summary>
public sealed class PressPairCounter
{
    private readonly SortedDictionary<byte, Tally> _buttons = [];

    public IReadOnlyList<ButtonPairCount> Counts =>
        [.. _buttons.Select(pair => new ButtonPairCount(pair.Key, pair.Value.Pairs, pair.Value.PressesWithoutRelease, pair.Value.ReleasesWithoutPress))];

    public void Add(ObcButtonState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!_buttons.TryGetValue(state.Button, out var counts))
        {
            counts = new Tally();
            _buttons[state.Button] = counts;
        }

        if (state.IsReleased)
        {
            if (counts.Held)
            {
                counts.Pairs++;
                counts.Held = false;
            }
            else
            {
                counts.ReleasesWithoutPress++;
            }
        }
        else if (counts.Held)
        {
            counts.PressesWithoutRelease++;
        }
        else
        {
            counts.Held = true;
        }
    }

    /// <summary>The connection ended: a press still open will never get its release.</summary>
    public void ConnectionEnded()
    {
        foreach (var counts in _buttons.Values.Where(counts => counts.Held))
        {
            counts.PressesWithoutRelease++;
            counts.Held = false;
        }
    }

    private sealed class Tally
    {
        public int Pairs { get; set; }

        public int PressesWithoutRelease { get; set; }

        public int ReleasesWithoutPress { get; set; }

        public bool Held { get; set; }
    }
}
