namespace OpenBikeClick.Core.Obc;

/// <summary>A decoded OpenBikeControl message.</summary>
public abstract record ObcMessage;

/// <summary>Button state (<c>0x01</c>) with one button: value <c>0x01</c> pressed, <c>0x00</c> released.</summary>
public sealed record ObcButtonState(byte Button, byte Value) : ObcMessage
{
    public bool IsPressed => Value == 0x01;

    public bool IsReleased => Value == 0x00;
}

/// <summary>Device Status (<c>0x02</c>); a battery of <c>null</c> was sent as <c>0xFF</c> (unknown).</summary>
public sealed record ObcDeviceStatus(int? BatteryPercent, bool Connected) : ObcMessage;

/// <summary>Keep-alive (<c>0x00</c>), one byte from the client; this app reads and ignores it.</summary>
public sealed record ObcKeepAlive : ObcMessage;

/// <summary>Haptic feedback request (<c>0x03</c>); this app reads and ignores it.</summary>
public sealed record ObcHaptic(byte Pattern, byte Duration, byte Intensity) : ObcMessage;

/// <summary>App Info (<c>0x04</c>): the trainer app's id, version and supported buttons; no buttons means all.</summary>
public sealed record ObcAppInfo(string AppId, string AppVersion, IReadOnlyList<byte> Buttons) : ObcMessage
{
    public bool SupportsAllButtons => Buttons.Count == 0;

    /// <summary>Whether the app accepts both shift up and shift down.</summary>
    public bool SupportsShifting => Supports(ObcButtons.ShiftUp) && Supports(ObcButtons.ShiftDown);

    /// <summary>Whether the app accepts both steer left and steer right.</summary>
    public bool SupportsSteering => Supports(ObcButtons.SteerLeft) && Supports(ObcButtons.SteerRight);

    public bool Supports(byte button) => SupportsAllButtons || Buttons.Contains(button);

    public bool Equals(ObcAppInfo? other) =>
        other is not null && AppId == other.AppId && AppVersion == other.AppVersion && Buttons.SequenceEqual(other.Buttons);

    public override int GetHashCode() => HashCode.Combine(AppId, AppVersion, Buttons.Count);
}

/// <summary>Bytes that could not be framed or decoded; they are logged and discarded.</summary>
public sealed record ObcUnreadable(byte[] Data, string Reason) : ObcMessage;
