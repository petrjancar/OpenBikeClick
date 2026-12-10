using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>Loads a ClickProbe capture fixture and replays it through the pure Core code.</summary>
internal sealed class Capture
{
    private Capture(IReadOnlyList<RawTrafficRecord> records) => Records = records;

    public IReadOnlyList<RawTrafficRecord> Records { get; }

    public static Capture Load(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClickV2", name);
        var records = new List<RawTrafficRecord>();

        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0 || RawDumpFormat.IsComment(line))
            {
                continue;
            }

            Assert.True(RawDumpFormat.TryParse(line, out var record), $"Malformed fixture line: {line}");
            records.Add(record!);
        }

        return new Capture(records);
    }

    public IEnumerable<RawTrafficRecord> Where(RawDirection direction, Guid? characteristic = null) =>
        Records.Where(r => r.Direction == direction && (characteristic is null || r.Source == characteristic.ToString()));

    /// <summary>Async notifications decoded in order.</summary>
    public IReadOnlyList<ClickMessage> Messages() =>
        [.. Where(RawDirection.Notification, ClickUuids.Async).Select(r => ClickMessageDecoder.Decode(r.Data))];

    /// <summary>
    /// Button events as the session produces them: decoded button states through the edge detector,
    /// which restarts from "all released" at every connection (each advertisement starts one).
    /// </summary>
    public IReadOnlyList<ButtonEvent> ButtonEvents()
    {
        var detector = new ButtonEdgeDetector();
        var events = new List<ButtonEvent>();

        foreach (var record in Records)
        {
            if (record.Direction == RawDirection.Advertisement)
            {
                detector.Reset();
            }
            else if (record.Direction == RawDirection.Notification
                && record.Source == ClickUuids.Async.ToString()
                && ClickMessageDecoder.Decode(record.Data) is ButtonStateMessage state)
            {
                events.AddRange(detector.Process(state.Pressed, record.Timestamp));
            }
        }

        return events;
    }

    public IReadOnlyList<ClickV2Buttons> Presses() =>
        [.. ButtonEvents().Where(e => e.Kind == ButtonEventKind.Press).Select(e => e.Button)];
}
