namespace OpenBikeClick.Core.Controllers;

public enum RawDirection
{
    /// <summary>An advertisement; the source is the device address.</summary>
    Advertisement,

    Notification,
    Indication,
    Write,
    Read,

    /// <summary>The link dropped; there is no source and no data.</summary>
    Disconnect,
}

/// <summary>One piece of raw Bluetooth traffic for the raw dump.</summary>
/// <param name="Source">Characteristic UUID, device address for advertisements, or empty for disconnects.</param>
public sealed record RawTrafficRecord(DateTimeOffset Timestamp, RawDirection Direction, string Source, byte[] Data)
{
    public bool Equals(RawTrafficRecord? other) =>
        other is not null
        && Timestamp == other.Timestamp
        && Direction == other.Direction
        && Source == other.Source
        && Data.AsSpan().SequenceEqual(other.Data);

    public override int GetHashCode() => HashCode.Combine(Timestamp, Direction, Source, Data.Length);
}
