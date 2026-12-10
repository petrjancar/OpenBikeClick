using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Controllers.WinRt;

namespace OpenBikeClick.ClickProbe;

/// <summary><c>scan</c>: lists Zwift controllers in range without connecting.</summary>
internal static class ScanCommand
{
    public static async Task<int> RunAsync(ProbeArguments arguments, CancellationToken cancellationToken)
    {
        using var file = arguments.Dump ? ProbeOutput.CreateCaptureFile("scan") : null;
        var dump = new RawDumpLogger(arguments.Dump, file is null ? [Console.Out] : [Console.Out, file]);
        dump.Comment($"ClickProbe scan --seconds {arguments.ScanSeconds}");

        using var transport = new WinRtControllerTransport();
        using var scanner = new ControllerScanner(transport, TimeProvider.System);
        var lastRecord = new Dictionary<ulong, RawTrafficRecord>();
        var controllers = new Dictionary<ulong, DiscoveredController>();
        var gate = new Lock();

        scanner.RawTraffic += (_, record) =>
        {
            dump.Log(record);
            if (BluetoothAddress.TryParse(record.Source, out var address))
            {
                lock (gate)
                {
                    lastRecord[address] = record;
                }
            }
        };

        scanner.ControllerSeen += (_, controller) =>
        {
            bool first;
            string data;
            lock (gate)
            {
                first = controllers.TryAdd(controller.Address, controller);
                controllers[controller.Address] = controller;
                data = lastRecord.TryGetValue(controller.Address, out var record) ? RawDumpFormat.ToHex(record.Data) : string.Empty;
            }

            if (first)
            {
                ProbeOutput.Line(controller.SeenAt, $"{Describe(controller)}  manufacturer data: {data}");
            }
        };

        Console.WriteLine($"Scanning for {arguments.ScanSeconds} s. Press a button on each controller to wake it.");
        scanner.Start();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(arguments.ScanSeconds), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Ctrl+C ends the scan early.
        }

        scanner.Stop();

        Console.WriteLine();
        Console.WriteLine($"{controllers.Count} Zwift controller(s) found:");
        foreach (var controller in controllers.Values.OrderBy(c => c.Address))
        {
            Console.WriteLine($"  {Describe(controller)}");
        }

        return controllers.Count > 0 ? 0 : 2;
    }

    private static string Describe(DiscoveredController controller) =>
        $"{BluetoothAddress.Format(controller.Address)}  {controller.Identity.DisplayName,-16}  " +
        $"{(controller.Identity.IsSupported ? "supported" : "not supported"),-13}  " +
        $"RSSI {controller.Rssi} dBm  name: {controller.LocalName ?? "(none yet)"}";
}
