using System.Globalization;
using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.ClickProbe;

/// <summary>Console output with local timestamps, and the optional capture file.</summary>
internal static class ProbeOutput
{
    private static readonly Dictionary<Guid, string> KnownUuids = new()
    {
        [ClickUuids.Async] = "Zwift async (button and status messages)",
        [ClickUuids.SyncRx] = "Zwift sync RX (commands)",
        [ClickUuids.SyncTx] = "Zwift sync TX (replies)",
        [ClickUuids.ZwiftUuid(0x0001)] = "Zwift controller service",
        [ClickUuids.BluetoothUuid(0xFC82)] = "Zwift service (0xFC82)",
        [ClickUuids.BluetoothUuid(0x1800)] = "Generic Access",
        [ClickUuids.BluetoothUuid(0x1801)] = "Generic Attribute",
        [ClickUuids.BatteryService] = "Battery Service",
        [ClickUuids.BatteryLevel] = "Battery Level",
        [ClickUuids.DeviceInformationService] = "Device Information",
        [ClickUuids.FirmwareRevision] = "Firmware Revision",
    };

    public static void Line(string text) => Line(DateTimeOffset.Now, text);

    public static void Line(DateTimeOffset at, string text) =>
        Console.WriteLine($"{at.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)}  {text}");

    public static string NameOf(Guid uuid) => KnownUuids.GetValueOrDefault(uuid, "unknown");

    public static string Milliseconds(TimeSpan? span) =>
        span is { } value ? value.TotalMilliseconds.ToString("0.##", CultureInfo.InvariantCulture) + " ms" : "unknown";

    public static string Seconds(TimeSpan span) => span.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";

    /// <summary>Creates <c>captures\&lt;time&gt;-&lt;model&gt;-&lt;side&gt;.log</c> in the current directory.</summary>
    public static StreamWriter CreateCaptureFile(string label)
    {
        var directory = Path.Combine(Environment.CurrentDirectory, "captures");
        Directory.CreateDirectory(directory);
        var name = $"{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{label}.log";
        var path = Path.Combine(directory, name);
        Console.WriteLine($"Writing capture to {path}");
        return new StreamWriter(path) { AutoFlush = true };
    }

    public static string Label(ControllerIdentity identity) =>
        identity.Side == ControllerSide.None
            ? identity.Model.ToString().ToLowerInvariant()
            : $"{identity.Model.ToString().ToLowerInvariant()}-{identity.Side.ToString().ToLowerInvariant()}";

    public static string Describe(CharacteristicProperties properties) =>
        properties == CharacteristicProperties.None ? "none" : properties.ToString().Replace(", ", " | ", StringComparison.Ordinal);
}
