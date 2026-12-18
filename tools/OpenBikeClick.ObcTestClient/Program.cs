using System.Globalization;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Obc.Windows;
using OpenBikeClick.ObcTestClient;

if (!TestClientArguments.TryParse(args, out var arguments, out var error))
{
    Console.Error.WriteLine(error);
    Console.Error.WriteLine();
    Console.Error.WriteLine(TestClientArguments.Usage);
    return 1;
}

if (arguments.Help)
{
    Console.WriteLine(TestClientArguments.Usage);
    return 0;
}

using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(arguments.Minutes));
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var counter = new PressPairCounter();
var gate = new Lock();
var options = new ObcClientOptions
{
    Host = arguments.Host,
    Port = arguments.Port,
    AppInfo = new ObcAppInfo(arguments.AppId, arguments.AppVersion, arguments.Buttons),
};
var client = new ObcClient(new TcpObcConnector(), new DnsServiceBrowser(), options, TimeProvider.System);
client.Connected += (_, endpoint) => Line(DateTimeOffset.Now, $"Connected to {endpoint}; sent App Info {arguments.AppId} {arguments.AppVersion}, buttons {ButtonList(arguments.Buttons)}");
client.Disconnected += (_, reason) =>
{
    lock (gate)
    {
        counter.ConnectionEnded();
    }

    Line(DateTimeOffset.Now, $"Disconnected: {reason}");
};
client.MessageReceived += (_, received) =>
{
    if (received.Message is ObcButtonState state)
    {
        lock (gate)
        {
            counter.Add(state);
        }
    }

    Line(received.ReceivedAt, Describe(received.Message));
};

Line(DateTimeOffset.Now, arguments.Host is null
    ? "Looking for OpenBikeClick through mDNS (5 s)"
    : $"Connecting to {arguments.Host}:{arguments.Port}");
await client.RunAsync(cancellation.Token);

lock (gate)
{
    counter.ConnectionEnded();
    Console.WriteLine();
    Console.WriteLine("Summary:");
    if (counter.Counts.Count == 0)
    {
        Console.WriteLine("  no button messages");
    }

    foreach (var count in counter.Counts)
    {
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  {ButtonName(count.Button),-12} {count.Pairs} pair(s), {count.PressesWithoutRelease} press(es) without release, {count.ReleasesWithoutPress} release(s) without press"));
    }
}

return 0;

static void Line(DateTimeOffset at, string text) =>
    Console.WriteLine($"{at.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)}  {text}");

static string Hex(params byte[] bytes) => Convert.ToHexString(bytes).Chunk(2).Select(pair => new string(pair)).Aggregate((a, b) => a + " " + b);

static string ButtonName(byte button) => button switch
{
    ObcButtons.ShiftUp => "shift up",
    ObcButtons.ShiftDown => "shift down",
    ObcButtons.SteerLeft => "steer left",
    ObcButtons.SteerRight => "steer right",
    _ => $"button {button:X2}",
};

static string ButtonList(IReadOnlyList<byte> buttons) => buttons.Count == 0 ? "all" : string.Join(",", buttons.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));

static string Describe(ObcMessage message) => message switch
{
    ObcButtonState state => $"{Hex(0x01, state.Button, state.Value)}  {ButtonName(state.Button)} {(state.IsPressed ? "pressed" : state.IsReleased ? "released" : $"value {state.Value}")}",
    ObcDeviceStatus status => $"{Hex(ObcMessages.DeviceStatus(status.BatteryPercent, status.Connected))}  status: battery {(status.BatteryPercent is { } battery ? $"{battery} %" : "unknown")}, controller {(status.Connected ? "connected" : "not connected")}",
    ObcUnreadable unreadable => $"{Hex(unreadable.Data)}  unreadable: {unreadable.Reason}",
    _ => message.ToString() ?? string.Empty,
};
