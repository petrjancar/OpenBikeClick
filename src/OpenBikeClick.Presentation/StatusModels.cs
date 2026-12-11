namespace OpenBikeClick.Presentation;

/// <summary>The colour of a card's state dot.</summary>
public enum CardTone
{
    None,
    Ok,
    Busy,
    Idle,
    Warning,
    Error,
}

/// <summary>A Status page card: state, two lines, and optionally the battery and an action button.</summary>
public sealed record StatusCard(CardTone Tone, string State, string Line1, string Line2, string? Battery = null, string? Action = null);

public enum MessageSeverity
{
    Error,
    Warning,
    Info,
}

/// <summary>What a message bar's button does.</summary>
public enum MessageAction
{
    None,
    OpenBluetoothSettings,
    TryAgain,
}

/// <summary>A message bar at the top of the Status page.</summary>
public sealed record MessageBarModel(MessageSeverity Severity, string Title, string Message, MessageAction Action = MessageAction.None)
{
    public string? ActionText => Action switch
    {
        MessageAction.OpenBluetoothSettings => "Open Bluetooth settings",
        MessageAction.TryAgain => "Try again",
        _ => null,
    };
}
