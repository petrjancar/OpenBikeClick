namespace OpenBikeClick.Core.Obc;

/// <summary>A button message that was written to the client, with the time from controller notification to write completion (AC-2).</summary>
public sealed record ObcButtonSent(byte Button, bool Pressed, TimeSpan Latency);

/// <summary>A button event that was not sent, and why (FR-4).</summary>
public sealed record ObcButtonDropped(byte Button, bool Pressed, string Reason);

/// <summary>A client connecting or going away.</summary>
public sealed record ObcClientChange(string RemoteEndPoint, string? Reason);

/// <summary>Bytes written to or read from the client, for the raw log.</summary>
public sealed record ObcTraffic(DateTimeOffset At, bool Outgoing, byte[] Data);
