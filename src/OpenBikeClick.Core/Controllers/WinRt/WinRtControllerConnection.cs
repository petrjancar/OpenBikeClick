using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using OpenBikeClick.Core.Click;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Security.Cryptography;

namespace OpenBikeClick.Core.Controllers.WinRt;

/// <summary>
/// One GATT connection over Windows Bluetooth LE. Discovery bypasses the OS cache, characteristics
/// are matched by UUID across all services, and only the controller's sync RX characteristic can
/// be written (design D8).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over Windows Bluetooth APIs; checked on hardware.")]
internal sealed class WinRtControllerConnection : IControllerConnection
{
    private readonly BluetoothLEDevice _device;
    private readonly List<GattDeviceService> _services = [];
    private readonly Dictionary<Guid, GattCharacteristic> _characteristics = [];
    private readonly Dictionary<Guid, bool> _subscriptions = [];
    private BluetoothLEPreferredConnectionParametersRequest? _fastLink;
    private int _disconnected;

    public WinRtControllerConnection(BluetoothLEDevice device)
    {
        _device = device;
        _device.ConnectionStatusChanged += OnConnectionStatusChanged;
        _device.ConnectionParametersChanged += OnConnectionParametersChanged;
    }

    public event EventHandler<CharacteristicValue>? ValueChanged;

    public event EventHandler? Disconnected;

    public event EventHandler<TimeSpan>? ConnectionIntervalChanged;

    /// <summary>The interval Windows reports in units of 1.25 ms, or <c>null</c> when unknown.</summary>
    public TimeSpan? ConnectionInterval
    {
        get
        {
            try
            {
                // Windows reports an interval of 0 once the link is gone.
                var interval = _device.GetConnectionParameters().ConnectionInterval;
                return interval == 0 ? null : TimeSpan.FromMilliseconds(interval * 1.25);
            }
            catch (Exception exception) when (exception is InvalidOperationException or COMException)
            {
                return null;
            }
        }
    }

    /// <summary>Keeps a throughput-optimized request alive until the connection is disposed.</summary>
    public bool RequestFastLink()
    {
        _fastLink?.Dispose();
        _fastLink = _device.RequestPreferredConnectionParameters(BluetoothLEPreferredConnectionParameters.ThroughputOptimized);
        return _fastLink.Status == BluetoothLEPreferredConnectionParametersRequestStatus.Success;
    }

    public async Task<IReadOnlyList<GattServiceInfo>> DiscoverServicesAsync(CancellationToken cancellationToken)
    {
        var result = await _device.GetGattServicesAsync(BluetoothCacheMode.Uncached).AsTask(cancellationToken).ConfigureAwait(false);
        if (result.Status != GattCommunicationStatus.Success)
        {
            throw new InvalidOperationException($"Service discovery failed: {result.Status}.");
        }

        ReleaseServices();
        var services = new List<GattServiceInfo>();

        foreach (var service in result.Services)
        {
            _services.Add(service);
            var characteristics = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask(cancellationToken).ConfigureAwait(false);
            var infos = new List<GattCharacteristicInfo>();

            if (characteristics.Status == GattCommunicationStatus.Success)
            {
                foreach (var characteristic in characteristics.Characteristics)
                {
                    _characteristics.TryAdd(characteristic.Uuid, characteristic);
                    infos.Add(new GattCharacteristicInfo(characteristic.Uuid, Map(characteristic.CharacteristicProperties)));
                }
            }

            services.Add(new GattServiceInfo(service.Uuid, infos));
        }

        return services;
    }

    public async Task SubscribeAsync(Guid characteristic, CancellationToken cancellationToken)
    {
        var target = Find(characteristic);
        var notify = target.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify);
        var value = notify
            ? GattClientCharacteristicConfigurationDescriptorValue.Notify
            : GattClientCharacteristicConfigurationDescriptorValue.Indicate;

        var status = await target.WriteClientCharacteristicConfigurationDescriptorAsync(value).AsTask(cancellationToken).ConfigureAwait(false);
        if (status != GattCommunicationStatus.Success)
        {
            throw new InvalidOperationException($"Subscribing to {characteristic} failed: {status}.");
        }

        if (_subscriptions.TryAdd(characteristic, !notify))
        {
            target.ValueChanged += OnValueChanged;
        }
    }

    public async Task WriteAsync(Guid characteristic, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        if (characteristic != ClickUuids.SyncRx)
        {
            throw new InvalidOperationException($"Writing to {characteristic} is not allowed.");
        }

        var target = Find(characteristic);
        var option = target.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse)
            ? GattWriteOption.WriteWithoutResponse
            : GattWriteOption.WriteWithResponse;

        var buffer = CryptographicBuffer.CreateFromByteArray(data.ToArray());
        var result = await target.WriteValueWithResultAsync(buffer, option).AsTask(cancellationToken).ConfigureAwait(false);
        if (result.Status != GattCommunicationStatus.Success)
        {
            throw new InvalidOperationException($"Writing to {characteristic} failed: {result.Status}.");
        }
    }

    public async Task<byte[]> ReadAsync(Guid characteristic, CancellationToken cancellationToken)
    {
        var result = await Find(characteristic).ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(cancellationToken).ConfigureAwait(false);
        if (result.Status != GattCommunicationStatus.Success)
        {
            throw new InvalidOperationException($"Reading {characteristic} failed: {result.Status}.");
        }

        CryptographicBuffer.CopyToByteArray(result.Value, out var data);
        return data ?? [];
    }

    public ValueTask DisposeAsync()
    {
        _device.ConnectionStatusChanged -= OnConnectionStatusChanged;
        _device.ConnectionParametersChanged -= OnConnectionParametersChanged;
        _fastLink?.Dispose();
        _fastLink = null;
        ReleaseServices();
        _device.Dispose();
        return ValueTask.CompletedTask;
    }

    private static CharacteristicProperties Map(GattCharacteristicProperties properties)
    {
        var result = CharacteristicProperties.None;
        if (properties.HasFlag(GattCharacteristicProperties.Read))
        {
            result |= CharacteristicProperties.Read;
        }

        if (properties.HasFlag(GattCharacteristicProperties.Write))
        {
            result |= CharacteristicProperties.Write;
        }

        if (properties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse))
        {
            result |= CharacteristicProperties.WriteWithoutResponse;
        }

        if (properties.HasFlag(GattCharacteristicProperties.Notify))
        {
            result |= CharacteristicProperties.Notify;
        }

        if (properties.HasFlag(GattCharacteristicProperties.Indicate))
        {
            result |= CharacteristicProperties.Indicate;
        }

        return result;
    }

    private GattCharacteristic Find(Guid characteristic) =>
        _characteristics.TryGetValue(characteristic, out var found)
            ? found
            : throw new InvalidOperationException($"Characteristic {characteristic} was not discovered.");

    private void OnValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
    {
        CryptographicBuffer.CopyToByteArray(args.CharacteristicValue, out var data);
        var isIndication = _subscriptions.TryGetValue(sender.Uuid, out var indication) && indication;
        ValueChanged?.Invoke(this, new CharacteristicValue(sender.Uuid, data ?? [], isIndication));
    }

    private void OnConnectionParametersChanged(BluetoothLEDevice sender, object args)
    {
        if (ConnectionInterval is { } interval)
        {
            ConnectionIntervalChanged?.Invoke(this, interval);
        }
    }

    private void OnConnectionStatusChanged(BluetoothLEDevice sender, object args)
    {
        if (sender.ConnectionStatus == BluetoothConnectionStatus.Disconnected && Interlocked.Exchange(ref _disconnected, 1) == 0)
        {
            Disconnected?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ReleaseServices()
    {
        foreach (var characteristic in _characteristics.Values)
        {
            characteristic.ValueChanged -= OnValueChanged;
        }

        foreach (var service in _services)
        {
            service.Dispose();
        }

        _characteristics.Clear();
        _subscriptions.Clear();
        _services.Clear();
    }
}
