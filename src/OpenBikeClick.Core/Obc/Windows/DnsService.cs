using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.NetworkManagement.Dns;

namespace OpenBikeClick.Core.Obc.Windows;

/// <summary>
/// Shared plumbing for the Windows DNS service API (DnsServiceRegister and friends, windns.h), which hands
/// work to the built-in mDNS responder instead of opening a second listener on port 5353 (design D6).
/// Callbacks find their caller through an id in a static table, so a late callback after a cancel or a
/// timeout finds nothing and does nothing.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over the Windows DNS service API; exercised by the developer steps.")]
internal static unsafe class DnsService
{
    public const uint RequestVersion1 = 1;
    public const uint Success = 0;
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(5);

    private static long _nextId;

    public static nint NextId() => (nint)Interlocked.Increment(ref _nextId);

    public static string Text(PWSTR value) => value.Value is null ? string.Empty : new string(value.Value);

    public static string FullName(string serviceType) => serviceType.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ? serviceType : serviceType + ".local";

    public static DiscoveredService ToService(DNS_SERVICE_INSTANCE* instance, string serviceType)
    {
        var addresses = new List<string>();
        if (instance->ip4Address is not null)
        {
            addresses.Add(new IPAddress(*instance->ip4Address).ToString());
        }

        if (instance->ip6Address is not null)
        {
            addresses.Add(new IPAddress(new ReadOnlySpan<byte>(instance->ip6Address, 16)).ToString());
        }

        var txt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < instance->dwPropertyCount; i++)
        {
            txt[Text(instance->keys[i])] = Text(instance->values[i]);
        }

        var name = Text(instance->pszInstanceName);
        var suffix = "." + FullName(serviceType);
        if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^suffix.Length];
        }

        return new DiscoveredService(name, Text(instance->pszHostName).TrimEnd('.'), addresses, instance->wPort, txt);
    }
}

/// <summary>Registers the OBC service with the Windows mDNS responder (FR-14, design D6).</summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over the Windows DNS service API; exercised by the developer steps.")]
public sealed class DnsServiceAdvertiser : IServiceAdvertiser
{
    private static readonly ConcurrentDictionary<nint, TaskCompletionSource<uint>> Pending = new();
    private static readonly unsafe PDNS_SERVICE_REGISTER_COMPLETE Completed = OnCompleted;

    private readonly Lock _gate = new();
    private nint _instance;

    public async Task RegisterAsync(ServiceAdvertisement advertisement, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(advertisement);
        nint instance;
        lock (_gate)
        {
            if (_instance != 0)
            {
                throw new InvalidOperationException("The service is already registered.");
            }

            instance = Construct(advertisement);
        }

        var status = await Call(instance, register: true).WaitAsync(DnsService.CallTimeout, cancellationToken).ConfigureAwait(false);
        if (status != DnsService.Success)
        {
            Free(instance);
            throw new Win32Exception((int)status, $"DnsServiceRegister failed with {status}");
        }

        lock (_gate)
        {
            _instance = instance;
        }
    }

    public async Task UnregisterAsync()
    {
        nint instance;
        lock (_gate)
        {
            instance = _instance;
            _instance = 0;
        }

        if (instance == 0)
        {
            return;
        }

        try
        {
            var status = await Call(instance, register: false).WaitAsync(DnsService.CallTimeout).ConfigureAwait(false);
            if (status != DnsService.Success)
            {
                throw new Win32Exception((int)status, $"DnsServiceDeRegister failed with {status}");
            }
        }
        finally
        {
            Free(instance);
        }
    }

    private static unsafe nint Construct(ServiceAdvertisement advertisement)
    {
        var keys = advertisement.TxtRecords.Select(record => record.Key).ToArray();
        var values = advertisement.TxtRecords.Select(record => record.Value).ToArray();
        var instance = PInvoke.DnsServiceConstructInstance(
            $"{advertisement.InstanceName}.{DnsService.FullName(advertisement.ServiceType)}",
            $"{Environment.MachineName}.local",
            null,
            null,
            checked((ushort)advertisement.Port),
            0,
            0,
            keys,
            values);
        return instance is null ? throw new InvalidOperationException("DnsServiceConstructInstance failed.") : (nint)instance;
    }

    private static unsafe void Free(nint instance) => PInvoke.DnsServiceFreeInstance((DNS_SERVICE_INSTANCE*)instance);

    private static unsafe Task<uint> Call(nint instance, bool register)
    {
        var id = DnsService.NextId();
        var completion = new TaskCompletionSource<uint>(TaskCreationOptions.RunContinuationsAsynchronously);
        Pending[id] = completion;
        var request = new DNS_SERVICE_REGISTER_REQUEST
        {
            Version = DnsService.RequestVersion1,
            pServiceInstance = (DNS_SERVICE_INSTANCE*)instance,
            pRegisterCompletionCallback = Completed,
            pQueryContext = (void*)id,
        };
        var result = register ? PInvoke.DnsServiceRegister(request) : PInvoke.DnsServiceDeRegister(request);
        if (result != PInvoke.DNS_REQUEST_PENDING)
        {
            Pending.TryRemove(id, out _);
            return Task.FromResult(result == DnsService.Success ? uint.MaxValue : result);
        }

        return completion.Task;
    }

    private static unsafe void OnCompleted(uint status, void* context, DNS_SERVICE_INSTANCE* instance)
    {
        if (instance is not null)
        {
            PInvoke.DnsServiceFreeInstance(instance);
        }

        if (Pending.TryRemove((nint)context, out var completion))
        {
            completion.TrySetResult(status);
        }
    }
}

/// <summary>Finds and resolves mDNS service instances through the Windows mDNS responder (design D6, D10).</summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over the Windows DNS service API; exercised by the developer steps.")]
public sealed class DnsServiceBrowser : IServiceBrowser
{
    private const ushort PtrRecord = 12;
    private static readonly TimeSpan ResolveTimeout = TimeSpan.FromSeconds(3);
    private static readonly ConcurrentDictionary<nint, ConcurrentDictionary<string, byte>> Browses = new();
    private static readonly ConcurrentDictionary<nint, (TaskCompletionSource<DiscoveredService?> Completion, string ServiceType)> Resolves = new();
    private static readonly unsafe PDNS_SERVICE_RESOLVE_COMPLETE Resolved = OnResolved;

    public async Task<IReadOnlyList<DiscoveredService>> BrowseAsync(string serviceType, TimeSpan duration, CancellationToken cancellationToken)
    {
        var names = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        var browse = StartBrowse(DnsService.FullName(serviceType), names);
        try
        {
            await Task.Delay(duration, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            StopBrowse(browse);
        }

        var services = new List<DiscoveredService>();
        foreach (var name in names.Keys.Order(StringComparer.OrdinalIgnoreCase))
        {
            if (await ResolveAsync(name, serviceType, cancellationToken).ConfigureAwait(false) is { } service)
            {
                services.Add(service);
            }
        }

        return services;
    }

    private static unsafe (nint Id, nint Name, nint Cancel) StartBrowse(string queryName, ConcurrentDictionary<string, byte> names)
    {
        var id = DnsService.NextId();
        Browses[id] = names;
        var name = Marshal.StringToHGlobalUni(queryName);
        var cancel = (DNS_SERVICE_CANCEL*)NativeMemory.AllocZeroed((nuint)sizeof(DNS_SERVICE_CANCEL));
        var request = new DNS_SERVICE_BROWSE_REQUEST
        {
            Version = DnsService.RequestVersion1,
            QueryName = new PCWSTR((char*)name),
            pQueryContext = (void*)id,
        };
        request.Anonymous.pBrowseCallback = &OnBrowse;
        var result = PInvoke.DnsServiceBrowse(request, cancel);
        if (result != PInvoke.DNS_REQUEST_PENDING)
        {
            Browses.TryRemove(id, out _);
            Marshal.FreeHGlobal(name);
            NativeMemory.Free(cancel);
            throw new Win32Exception(result, $"DnsServiceBrowse failed with {result}");
        }

        return (id, name, (nint)cancel);
    }

    private static unsafe void StopBrowse((nint Id, nint Name, nint Cancel) browse)
    {
        PInvoke.DnsServiceBrowseCancel((DNS_SERVICE_CANCEL*)browse.Cancel);
        Browses.TryRemove(browse.Id, out _);
        Marshal.FreeHGlobal(browse.Name);
        NativeMemory.Free((void*)browse.Cancel);
    }

    private static async Task<DiscoveredService?> ResolveAsync(string instanceName, string serviceType, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<DiscoveredService?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (id, name, cancel) = StartResolve(instanceName, serviceType, completion);
        if (id == 0)
        {
            return null;
        }

        try
        {
            return await completion.Task.WaitAsync(ResolveTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            StopResolve(id, name, cancel, completion.Task.IsCompleted);
        }
    }

    private static unsafe (nint Id, nint Name, nint Cancel) StartResolve(string instanceName, string serviceType, TaskCompletionSource<DiscoveredService?> completion)
    {
        var id = DnsService.NextId();
        Resolves[id] = (completion, serviceType);
        var name = Marshal.StringToHGlobalUni(instanceName);
        var cancel = (DNS_SERVICE_CANCEL*)NativeMemory.AllocZeroed((nuint)sizeof(DNS_SERVICE_CANCEL));
        var request = new DNS_SERVICE_RESOLVE_REQUEST
        {
            Version = DnsService.RequestVersion1,
            QueryName = new PWSTR((char*)name),
            pResolveCompletionCallback = Resolved,
            pQueryContext = (void*)id,
        };
        if (PInvoke.DnsServiceResolve(request, cancel) != PInvoke.DNS_REQUEST_PENDING)
        {
            Resolves.TryRemove(id, out _);
            Marshal.FreeHGlobal(name);
            NativeMemory.Free(cancel);
            return (0, 0, 0);
        }

        return (id, name, (nint)cancel);
    }

    private static unsafe void StopResolve(nint id, nint name, nint cancel, bool completed)
    {
        if (!completed)
        {
            PInvoke.DnsServiceResolveCancel((DNS_SERVICE_CANCEL*)cancel);
        }

        Resolves.TryRemove(id, out _);
        Marshal.FreeHGlobal(name);
        NativeMemory.Free((void*)cancel);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe void OnBrowse(uint status, void* context, DNS_RECORDW* records)
    {
        try
        {
            if (status == DnsService.Success && Browses.TryGetValue((nint)context, out var names))
            {
                for (var record = records; record is not null; record = record->pNext)
                {
                    if (record->wType == PtrRecord)
                    {
                        names.TryAdd(DnsService.Text(record->Data.PTR.pNameHost), 0);
                    }
                }
            }
        }
        catch
        {
            // An exception must not cross back into native code.
        }
        finally
        {
            if (records is not null)
            {
                PInvoke.DnsFree(records, DNS_FREE_TYPE.DnsFreeRecordList);
            }
        }
    }

    private static unsafe void OnResolved(uint status, void* context, DNS_SERVICE_INSTANCE* instance)
    {
        try
        {
            if (Resolves.TryRemove((nint)context, out var pending))
            {
                pending.Completion.TrySetResult(status == DnsService.Success && instance is not null ? DnsService.ToService(instance, pending.ServiceType) : null);
            }
        }
        finally
        {
            if (instance is not null)
            {
                PInvoke.DnsServiceFreeInstance(instance);
            }
        }
    }
}
