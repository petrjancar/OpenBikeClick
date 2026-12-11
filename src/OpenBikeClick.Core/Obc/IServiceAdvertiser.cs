namespace OpenBikeClick.Core.Obc;

/// <summary>An mDNS service registration: instance name, service type, port and TXT records.</summary>
public sealed record ServiceAdvertisement(string InstanceName, string ServiceType, int Port, IReadOnlyList<KeyValuePair<string, string>> TxtRecords);

/// <summary>Advertises the OBC server over mDNS. The production adapter uses the Windows DNS service API (design D6).</summary>
public interface IServiceAdvertiser
{
    Task RegisterAsync(ServiceAdvertisement advertisement, CancellationToken cancellationToken);

    Task UnregisterAsync();
}

/// <summary>A resolved mDNS service instance.</summary>
public sealed record DiscoveredService(string InstanceName, string HostName, IReadOnlyList<string> Addresses, int Port, IReadOnlyDictionary<string, string> TxtRecords);

/// <summary>Finds mDNS service instances, used by the test client (design D6, D10).</summary>
public interface IServiceBrowser
{
    Task<IReadOnlyList<DiscoveredService>> BrowseAsync(string serviceType, TimeSpan duration, CancellationToken cancellationToken);
}
