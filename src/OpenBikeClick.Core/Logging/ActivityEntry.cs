namespace OpenBikeClick.Core.Logging;

/// <summary>How an entry is shown and at which level it is logged.</summary>
public enum ActivityKind
{
    Info,

    /// <summary>A button message sent to MyWhoosh.</summary>
    Sent,

    /// <summary>A button message that could not be sent.</summary>
    Dropped,

    Warning,
    Error,

    /// <summary>Raw dump lines and OBC hex: written to the file only.</summary>
    Debug,
}

/// <summary>One log row: the approved log columns time, event, details and latency (winui-app design D7).</summary>
public sealed record ActivityEntry(DateTimeOffset At, ActivityKind Kind, string Event, string Details, string Latency = "")
{
    /// <summary>The latency column for rows without a latency.</summary>
    public const string NoLatency = "–";

    /// <summary>Whether the entry appears in the window's log; debug entries go to the file only.</summary>
    public bool ShownInWindow => Kind != ActivityKind.Debug;
}
