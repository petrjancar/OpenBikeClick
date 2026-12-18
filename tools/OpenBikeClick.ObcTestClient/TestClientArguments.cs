using System.Globalization;
using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.ObcTestClient;

/// <summary>Command-line arguments, parsed by hand (no extra dependencies).</summary>
internal sealed record TestClientArguments
{
    public bool Help { get; init; }

    public string? Host { get; init; }

    public int Port { get; init; } = ObcServiceInfo.DefaultPreferredPort;

    public string AppId { get; init; } = "obc-test-client";

    public string AppVersion { get; init; } = "1.0";

    /// <summary>The buttons listed in App Info; empty means all.</summary>
    public IReadOnlyList<byte> Buttons { get; init; } = [ObcButtons.ShiftUp, ObcButtons.ShiftDown, ObcButtons.SteerLeft, ObcButtons.SteerRight];

    public int Minutes { get; init; } = 10;

    public static string Usage => """
        ObcTestClient - stand in for MyWhoosh and print what an OpenBikeControl device sends

        Usage:
          ObcTestClient [--host H [--port P]] [--app-id X] [--app-version V]
                        [--buttons all|01,02,18,19,...] [--minutes N]

          Without --host it looks for OpenBikeClick through mDNS for 5 s and connects to the
          first one it finds. It sends App Info, prints every message with a timestamp, and
          reconnects 1 s after the connection drops. On exit (after --minutes, default 10, or
          Ctrl+C) it prints the press/release pairs per button and any unpaired messages.

            --host         server address, for example 192.168.1.54 or 127.0.0.1
            --port         server port (default 47811)
            --app-id       App Info app id (default obc-test-client)
            --app-version  App Info version (default 1.0)
            --buttons      App Info button list: hex ids such as 01,02,18,19 (default), or all

          ObcTestClient --help
        """;

    public static bool TryParse(string[] args, out TestClientArguments arguments, out string? error)
    {
        var result = new TestClientArguments();
        arguments = result;
        error = null;
        var portGiven = false;

        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (option is "--help" or "-h" or "help")
            {
                arguments = new TestClientArguments { Help = true };
                return true;
            }

            var value = index + 1 < args.Length ? args[index + 1] : null;
            switch (option)
            {
                case "--host" when !string.IsNullOrWhiteSpace(value):
                    result = result with { Host = value };
                    break;
                case "--port" when TryNumber(value, 1, 65535, out var port):
                    result = result with { Port = port };
                    portGiven = true;
                    break;
                case "--app-id" when !string.IsNullOrEmpty(value):
                    result = result with { AppId = value };
                    break;
                case "--app-version" when !string.IsNullOrEmpty(value):
                    result = result with { AppVersion = value };
                    break;
                case "--buttons" when TryButtons(value, out var buttons):
                    result = result with { Buttons = buttons };
                    break;
                case "--minutes" when TryNumber(value, 1, 24 * 60, out var minutes):
                    result = result with { Minutes = minutes };
                    break;
                default:
                    error = value is null || option is not ("--host" or "--port" or "--app-id" or "--app-version" or "--buttons" or "--minutes")
                        ? $"Unknown option '{option}'."
                        : $"Invalid value '{value}' for {option}.";
                    return false;
            }

            index++;
        }

        if (portGiven && result.Host is null)
        {
            error = "--port needs --host; without --host the server is found through mDNS.";
            return false;
        }

        arguments = result;
        return true;
    }

    private static bool TryNumber(string? text, int min, int max, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

    private static bool TryButtons(string? text, out IReadOnlyList<byte> buttons)
    {
        buttons = [];
        if (text is null)
        {
            return false;
        }

        if (text == "all")
        {
            return true;
        }

        var list = new List<byte>();
        foreach (var part in text.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!byte.TryParse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var button) || button == 0)
            {
                return false;
            }

            list.Add(button);
        }

        buttons = list;
        return list.Count > 0;
    }
}
