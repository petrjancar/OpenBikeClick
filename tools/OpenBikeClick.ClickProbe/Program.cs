using OpenBikeClick.ClickProbe;

if (!ProbeArguments.TryParse(args, out var arguments, out var error))
{
    Console.Error.WriteLine(error);
    Console.Error.WriteLine();
    Console.Error.WriteLine(ProbeArguments.Usage);
    return 1;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

return arguments.Command switch
{
    ProbeCommand.Scan => await ScanCommand.RunAsync(arguments, cancellation.Token),
    ProbeCommand.Connect or ProbeCommand.Serve => await ConnectCommand.RunAsync(arguments, cancellation.Token),
    _ => ShowUsage(),
};

static int ShowUsage()
{
    Console.WriteLine(ProbeArguments.Usage);
    return 0;
}
