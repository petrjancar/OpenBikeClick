using System.Globalization;

namespace OpenBikeClick.Core.Controllers;

/// <summary>
/// The raw dump line format shared by ClickProbe captures and test fixtures (design D6):
/// tab-separated UTC timestamp, direction letter, source, hex bytes. Lines starting with
/// <c>#</c> are comments.
/// </summary>
public static class RawDumpFormat
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    private const char Separator = '\t';

    public static string Format(RawTrafficRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return string.Join(
            Separator,
            record.Timestamp.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture),
            Letter(record.Direction),
            record.Source,
            ToHex(record.Data));
    }

    public static bool IsComment(string line) => line.StartsWith('#');

    public static bool TryParse(string? line, out RawTrafficRecord? record)
    {
        record = null;
        var parts = line?.Split(Separator);
        if (parts is not { Length: 4 })
        {
            return false;
        }

        if (!DateTimeOffset.TryParseExact(parts[0], TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp)
            || !TryDirection(parts[1], out var direction)
            || !TryFromHex(parts[3], out var data))
        {
            return false;
        }

        record = new RawTrafficRecord(timestamp, direction, parts[2], data);
        return true;
    }

    /// <summary>Formats bytes as upper-case hex pairs separated by spaces, for example <c>23 08 FF</c>.</summary>
    public static string ToHex(ReadOnlySpan<byte> data) =>
        data.IsEmpty ? string.Empty : string.Join(' ', data.ToArray().Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));

    public static bool TryFromHex(string text, out byte[] data)
    {
        data = [];
        if (text.Length == 0)
        {
            return true;
        }

        var pairs = text.Split(' ');
        var result = new byte[pairs.Length];
        for (var index = 0; index < pairs.Length; index++)
        {
            if (pairs[index].Length != 2
                || !byte.TryParse(pairs[index], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out result[index]))
            {
                return false;
            }
        }

        data = result;
        return true;
    }

    private static string Letter(RawDirection direction) => direction switch
    {
        RawDirection.Advertisement => "A",
        RawDirection.Notification => "N",
        RawDirection.Indication => "I",
        RawDirection.Write => "W",
        RawDirection.Read => "R",
        RawDirection.Disconnect => "D",
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null),
    };

    private static bool TryDirection(string letter, out RawDirection direction)
    {
        direction = letter switch
        {
            "A" => RawDirection.Advertisement,
            "N" => RawDirection.Notification,
            "I" => RawDirection.Indication,
            "W" => RawDirection.Write,
            "R" => RawDirection.Read,
            "D" => RawDirection.Disconnect,
            _ => (RawDirection)(-1),
        };

        return Enum.IsDefined(direction);
    }
}
