namespace OpenBikeClick.Core.Click;

public enum HandshakeVariant
{
    /// <summary><c>"RideOn"</c> followed by <c>02 03</c>.</summary>
    Default,

    /// <summary><c>"RideOn"</c> alone.</summary>
    Plain,

    /// <summary>The default handshake followed by <c>00 08 00</c> and <c>00 08 10</c>, 100 ms apart.</summary>
    Extended,
}

/// <summary>A command the app may write to the controller's sync RX characteristic.</summary>
/// <remarks>Only <see cref="ClickCommands"/> creates commands, so nothing else can be written.</remarks>
public sealed class ClickCommand
{
    internal ClickCommand(string name, byte[] bytes)
    {
        Name = name;
        Bytes = bytes;
    }

    public string Name { get; }

    public ReadOnlyMemory<byte> Bytes { get; }

    public override string ToString() => Name;
}

/// <summary>The documented commands of the Click V2 protocol hypothesis (design.md).</summary>
public static class ClickCommands
{
    private static readonly byte[] RideOn = "RideOn"u8.ToArray();

    public static readonly ClickCommand HandshakeDefault = new("handshake", [.. RideOn, 0x02, 0x03]);
    public static readonly ClickCommand HandshakePlain = new("handshake (plain)", RideOn);
    public static readonly ClickCommand HandshakeExtendedFirst = new("handshake (extended, step 2)", [0x00, 0x08, 0x00]);
    public static readonly ClickCommand HandshakeExtendedSecond = new("handshake (extended, step 3)", [0x00, 0x08, 0x10]);

    /// <summary>Reboots the controller; it advertises again within seconds.</summary>
    public static readonly ClickCommand Reset = new("reset", [0x18]);

    /// <summary>Pause between the writes of a multi-step handshake.</summary>
    public static readonly TimeSpan HandshakeStepInterval = TimeSpan.FromMilliseconds(100);

    public static IReadOnlyList<ClickCommand> Handshake(HandshakeVariant variant) => variant switch
    {
        HandshakeVariant.Default => [HandshakeDefault],
        HandshakeVariant.Plain => [HandshakePlain],
        HandshakeVariant.Extended => [HandshakeDefault, HandshakeExtendedFirst, HandshakeExtendedSecond],
        _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null),
    };

    /// <summary>The controller answers the handshake with a value starting with <c>"RideOn"</c>.</summary>
    public static bool IsHandshakeReply(ReadOnlySpan<byte> data) => data.StartsWith(RideOn);
}
