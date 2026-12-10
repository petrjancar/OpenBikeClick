using System.Globalization;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.ClickProbe;

internal enum ProbeCommand
{
    Help,
    Scan,
    Connect,
}

/// <summary>Command-line arguments, parsed by hand (no extra dependencies).</summary>
internal sealed record ProbeArguments
{
    public ProbeCommand Command { get; init; }

    public ulong Address { get; init; }

    public bool Dump { get; init; }

    public bool FastLink { get; init; }

    public int ScanSeconds { get; init; } = 15;

    public int Minutes { get; init; } = 10;

    public HandshakeVariant Handshake { get; init; } = HandshakeVariant.Default;

    public int? ResetAfterSeconds { get; init; }

    public static string Usage => """
        ClickProbe - inspect a Zwift Click V2 over Bluetooth LE (no Windows pairing needed)

        Usage:
          ClickProbe scan [--seconds N] [--dump]
              Scan for N seconds (default 15) and print every Zwift controller once:
              address, model, side, supported, RSSI, local name and manufacturer data.

          ClickProbe connect <address> [--dump] [--handshake default|plain|extended]
                                       [--reset-after N] [--fast-link] [--minutes N]
              Connect to the controller at <address> (for example C1:23:45:67:89:AB), list its
              services, read battery and firmware, perform the handshake and print decoded events
              with timestamps. After a disconnect it waits for the controller to advertise again
              and reconnects, until --minutes (default 10) have passed or Ctrl+C is pressed.
                --handshake    default = "RideOn" + 02 03; plain = "RideOn";
                               extended = default, then 00 08 00 and 00 08 10, 100 ms apart
                --reset-after  write the reset command after N seconds without a button message
                --fast-link    ask Windows for a faster connection (shorter connection interval)

          --dump  also print every advertisement, notification, indication, read and write as a
                  raw dump line, and write the lines to captures\<time>-<model>-<side>.log

          ClickProbe --help
        """;

    public static bool TryParse(string[] args, out ProbeArguments arguments, out string? error)
    {
        arguments = new ProbeArguments();
        error = null;

        if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
        {
            return true;
        }

        var result = args[0] switch
        {
            "scan" => new ProbeArguments { Command = ProbeCommand.Scan },
            "connect" => new ProbeArguments { Command = ProbeCommand.Connect },
            _ => null,
        };

        if (result is null)
        {
            error = $"Unknown command '{args[0]}'.";
            return false;
        }

        var index = 1;
        if (result.Command == ProbeCommand.Connect)
        {
            if (args.Length < 2 || !BluetoothAddress.TryParse(args[1], out var address))
            {
                error = "connect needs a Bluetooth address such as C1:23:45:67:89:AB.";
                return false;
            }

            result = result with { Address = address };
            index = 2;
        }

        for (; index < args.Length; index++)
        {
            var option = args[index];
            string? value = index + 1 < args.Length ? args[index + 1] : null;

            switch (option)
            {
                case "--dump":
                    result = result with { Dump = true };
                    continue;

                case "--fast-link" when result.Command == ProbeCommand.Connect:
                    result = result with { FastLink = true };
                    continue;

                case "--seconds" when result.Command == ProbeCommand.Scan && TryPositive(value, out var seconds):
                    result = result with { ScanSeconds = seconds };
                    break;

                case "--minutes" when result.Command == ProbeCommand.Connect && TryPositive(value, out var minutes):
                    result = result with { Minutes = minutes };
                    break;

                case "--reset-after" when result.Command == ProbeCommand.Connect && TryPositive(value, out var resetAfter):
                    result = result with { ResetAfterSeconds = resetAfter };
                    break;

                case "--handshake" when result.Command == ProbeCommand.Connect && TryHandshake(value, out var handshake):
                    result = result with { Handshake = handshake };
                    break;

                default:
                    error = value is null || option is not ("--seconds" or "--minutes" or "--reset-after" or "--handshake")
                        ? $"Unknown option '{option}' for {args[0]}."
                        : $"Invalid value '{value}' for {option}.";
                    return false;
            }

            index++;
        }

        arguments = result;
        return true;
    }

    private static bool TryPositive(string? text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value > 0;

    private static bool TryHandshake(string? text, out HandshakeVariant variant)
    {
        variant = text switch
        {
            "default" => HandshakeVariant.Default,
            "plain" => HandshakeVariant.Plain,
            "extended" => HandshakeVariant.Extended,
            _ => (HandshakeVariant)(-1),
        };

        return Enum.IsDefined(variant);
    }
}
