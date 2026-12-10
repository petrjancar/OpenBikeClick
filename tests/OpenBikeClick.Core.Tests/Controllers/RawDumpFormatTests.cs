using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.Controllers;

public class RawDumpFormatTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 10, 18, 2, 11, 482, TimeSpan.Zero);
    private const string Async = "00000002-19ca-4651-86e5-fa29dcdd09d1";

    [Fact]
    public void Formats_the_documented_example()
    {
        var record = new RawTrafficRecord(Time, RawDirection.Notification, Async, [0x23, 0x08, 0xBF, 0xFF, 0xFF, 0xFF, 0x0F]);

        Assert.Equal($"2026-12-10T18:02:11.482Z\tN\t{Async}\t23 08 BF FF FF FF 0F", RawDumpFormat.Format(record));
    }

    [Fact]
    public void Formats_local_time_as_utc()
    {
        var local = new DateTimeOffset(2026, 12, 10, 19, 2, 11, 482, TimeSpan.FromHours(1));
        var record = new RawTrafficRecord(local, RawDirection.Disconnect, string.Empty, []);

        Assert.Equal("2026-12-10T18:02:11.482Z\tD\t\t", RawDumpFormat.Format(record));
    }

    [Theory]
    [InlineData(RawDirection.Advertisement, "A", "00:00:00:00:00:00", new byte[] { 0x4A, 0x09, 0x0A })]
    [InlineData(RawDirection.Notification, "N", Async, new byte[] { 0x19, 0x10, 0x50 })]
    [InlineData(RawDirection.Indication, "I", "00000004-19ca-4651-86e5-fa29dcdd09d1", new byte[] { 0x52, 0x69 })]
    [InlineData(RawDirection.Write, "W", "00000003-19ca-4651-86e5-fa29dcdd09d1", new byte[] { 0x18 })]
    [InlineData(RawDirection.Read, "R", "00002a19-0000-1000-8000-00805f9b34fb", new byte[] { 0x50 })]
    [InlineData(RawDirection.Disconnect, "D", "", new byte[] { })]
    public void Every_direction_round_trips(RawDirection direction, string letter, string source, byte[] data)
    {
        var record = new RawTrafficRecord(Time, direction, source, data);

        var line = RawDumpFormat.Format(record);

        Assert.Equal(letter, line.Split('\t')[1]);
        Assert.True(RawDumpFormat.TryParse(line, out var parsed));
        Assert.Equal(record, parsed);
    }

    [Fact]
    public void Unknown_direction_cannot_be_formatted()
    {
        var record = new RawTrafficRecord(Time, (RawDirection)42, Async, []);

        Assert.Throws<ArgumentOutOfRangeException>(() => RawDumpFormat.Format(record));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-12-10T18:02:11.482Z\tN\tsource")]
    [InlineData("2026-12-10T18:02:11.482Z\tN\tsource\t23\textra")]
    [InlineData("yesterday\tN\tsource\t23")]
    [InlineData("2026-12-10T18:02:11.482Z\tX\tsource\t23")]
    [InlineData("2026-12-10T18:02:11.482Z\tN\tsource\t2308")]
    [InlineData("2026-12-10T18:02:11.482Z\tN\tsource\t23 GG")]
    public void Malformed_lines_are_rejected(string? line)
    {
        Assert.False(RawDumpFormat.TryParse(line, out var record));
        Assert.Null(record);
    }

    [Fact]
    public void Comment_lines_are_recognised()
    {
        Assert.True(RawDumpFormat.IsComment("# ClickProbe capture"));
        Assert.False(RawDumpFormat.IsComment("2026-12-10T18:02:11.482Z\tD\t\t"));
    }

    [Fact]
    public void Hex_helpers_handle_empty_data()
    {
        Assert.Equal(string.Empty, RawDumpFormat.ToHex([]));
        Assert.True(RawDumpFormat.TryFromHex(string.Empty, out var data));
        Assert.Empty(data);
    }

    [Fact]
    public void Records_compare_by_content()
    {
        var first = new RawTrafficRecord(Time, RawDirection.Write, Async, [0x18]);
        var same = new RawTrafficRecord(Time, RawDirection.Write, Async, [0x18]);
        var other = new RawTrafficRecord(Time, RawDirection.Write, Async, [0x19]);

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, other);
        Assert.False(first.Equals(null));
    }
}
