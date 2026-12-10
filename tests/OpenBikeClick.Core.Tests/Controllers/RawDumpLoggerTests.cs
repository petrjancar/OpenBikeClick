using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.Controllers;

public class RawDumpLoggerTests
{
    private static readonly RawTrafficRecord Record = new(
        new DateTimeOffset(2026, 12, 10, 18, 2, 11, 482, TimeSpan.Zero),
        RawDirection.Notification,
        "00000002-19ca-4651-86e5-fa29dcdd09d1",
        [0x23, 0x08, 0xBF, 0xFF, 0xFF, 0xFF, 0x0F]);

    [Fact]
    public void Dump_on_writes_the_same_lines_to_every_writer()
    {
        using var console = new StringWriter();
        using var file = new StringWriter();
        var logger = new RawDumpLogger(true, console, file);

        logger.Comment("ClickProbe capture");
        logger.Log(Record);

        var expected = $"# ClickProbe capture{Environment.NewLine}{RawDumpFormat.Format(Record)}{Environment.NewLine}";
        Assert.True(logger.Enabled);
        Assert.Equal(expected, console.ToString());
        Assert.Equal(expected, file.ToString());
    }

    [Fact]
    public void Dump_off_writes_nothing()
    {
        using var console = new StringWriter();
        var logger = new RawDumpLogger(false, console);

        logger.Comment("ClickProbe capture");
        logger.Log(Record);

        Assert.False(logger.Enabled);
        Assert.Empty(console.ToString());
    }

    [Fact]
    public void Capture_written_by_the_logger_parses_back_record_by_record()
    {
        var time = Record.Timestamp;
        RawTrafficRecord[] records =
        [
            new(time, RawDirection.Advertisement, "00:00:00:00:00:00", [0x4A, 0x09, 0x0A]),
            new(time.AddMilliseconds(5), RawDirection.Write, "00000003-19ca-4651-86e5-fa29dcdd09d1", "RideOn"u8.ToArray()),
            Record,
            new(time.AddSeconds(62), RawDirection.Disconnect, string.Empty, []),
        ];
        using var file = new StringWriter();
        var logger = new RawDumpLogger(true, file);

        logger.Comment("ClickProbe connect --handshake default --minutes 6");
        foreach (var record in records)
        {
            logger.Log(record);
        }

        var parsed = file.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !RawDumpFormat.IsComment(line))
            .Select(line => RawDumpFormat.TryParse(line, out var record) ? record : null);

        Assert.Equal(records, parsed);
    }
}
