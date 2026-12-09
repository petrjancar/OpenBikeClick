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
}
