namespace OpenBikeClick.Core.Obc;

/// <summary>Settings of the OBC test client.</summary>
public sealed class ObcClientOptions
{
    /// <summary>The server's host; <c>null</c> finds it through mDNS.</summary>
    public string? Host { get; init; }

    public int Port { get; init; } = ObcServiceInfo.DefaultPreferredPort;

    /// <summary>What the client sends right after connecting; <c>null</c> sends nothing.</summary>
    public ObcAppInfo? AppInfo { get; init; } = new("obc-test-client", "1.0", [ObcButtons.ShiftUp, ObcButtons.ShiftDown, ObcButtons.SteerLeft, ObcButtons.SteerRight]);

    public TimeSpan BrowseDuration { get; init; } = TimeSpan.FromSeconds(5);

    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);
}

/// <summary>A message from the server, with when it arrived.</summary>
public sealed record ObcClientMessage(DateTimeOffset ReceivedAt, ObcMessage Message);

/// <summary>
/// The MyWhoosh stand-in: finds or is given the server, connects, sends App Info, reports every message,
/// and starts again 1 s after a drop or refusal (design D10).
/// </summary>
public sealed class ObcClient(IObcConnector connector, IServiceBrowser? browser, ObcClientOptions options, TimeProvider time)
{
    /// <summary>Raised with the endpoint once connected.</summary>
    public event EventHandler<string>? Connected;

    /// <summary>Raised with the reason when a connection ends or cannot be made.</summary>
    public event EventHandler<string>? Disconnected;

    public event EventHandler<ObcClientMessage>? MessageReceived;

    public event EventHandler<ObcTraffic>? Traffic;

    /// <summary>Runs until cancelled.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(cancellationToken).ConfigureAwait(false);
                await Task.Delay(options.RetryDelay, time, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        if (await ResolveAsync(cancellationToken).ConfigureAwait(false) is not var (host, port))
        {
            Disconnected?.Invoke(this, "no OpenBikeClick server found");
            return;
        }

        IObcConnection connection;
        try
        {
            connection = await connector.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Disconnected?.Invoke(this, $"cannot connect to {host}:{port}: {exception.Message}");
            return;
        }

        await using (connection.ConfigureAwait(false))
        {
            Connected?.Invoke(this, $"{host}:{port}");
            var reason = await ServeAsync(connection, cancellationToken).ConfigureAwait(false);
            Disconnected?.Invoke(this, reason);
        }
    }

    private async Task<(string Host, int Port)?> ResolveAsync(CancellationToken cancellationToken)
    {
        if (options.Host is { } host)
        {
            return (host, options.Port);
        }

        if (browser is null)
        {
            return null;
        }

        var services = await browser.BrowseAsync(ObcServiceInfo.ServiceType, options.BrowseDuration, cancellationToken).ConfigureAwait(false);
        var service = services.FirstOrDefault(s => s.InstanceName.StartsWith(ObcServiceInfo.Name, StringComparison.OrdinalIgnoreCase)) ?? services.FirstOrDefault();
        if (service is null)
        {
            return null;
        }

        var address = service.Addresses.FirstOrDefault(a => !a.Contains(':', StringComparison.Ordinal)) ?? service.Addresses.FirstOrDefault() ?? service.HostName;
        return (address, service.Port);
    }

    private async Task<string> ServeAsync(IObcConnection connection, CancellationToken cancellationToken)
    {
        var reader = new ObcStreamReader(ObcDirection.ServerToClient);
        var buffer = new byte[1024];
        try
        {
            if (options.AppInfo is { } appInfo)
            {
                var bytes = ObcMessages.AppInfo(appInfo);
                await connection.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
                Traffic?.Invoke(this, new ObcTraffic(time.GetUtcNow(), Outgoing: true, bytes));
            }

            while (true)
            {
                var read = await connection.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return "closed by the server";
                }

                var now = time.GetUtcNow();
                Traffic?.Invoke(this, new ObcTraffic(now, Outgoing: false, buffer[..read]));
                foreach (var message in reader.Read(buffer.AsSpan(0, read)))
                {
                    MessageReceived?.Invoke(this, new ObcClientMessage(now, message));
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return $"connection failed: {exception.Message}";
        }
    }
}
