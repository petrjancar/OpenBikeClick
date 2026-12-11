using System.Diagnostics.CodeAnalysis;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Security.Cryptography;

namespace OpenBikeClick.Core.Controllers.WinRt;

/// <summary>
/// Windows Bluetooth LE adapter: active advertisement scanning and GATT connections, without pairing.
/// Thin by design (design D2, D8); all decisions are in <see cref="ControllerSession"/>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin adapter over Windows Bluetooth APIs; checked on hardware.")]
public sealed class WinRtControllerTransport : IControllerTransport, IDisposable
{
    private readonly BluetoothLEAdvertisementWatcher _watcher = new() { ScanningMode = BluetoothLEScanningMode.Active };
    private readonly ScanCounter _scans = new();

    public WinRtControllerTransport()
    {
        _watcher.Received += OnReceived;
    }

    public event EventHandler<RawAdvertisement>? AdvertisementReceived;

    public void StartScanning()
    {
        if (_scans.Acquire() && _watcher.Status != BluetoothLEAdvertisementWatcherStatus.Started)
        {
            _watcher.Start();
        }
    }

    public void StopScanning()
    {
        if (_scans.Release())
        {
            StopWatcher();
        }
    }

    public async Task<IControllerConnection> ConnectAsync(ulong address, CancellationToken cancellationToken)
    {
        var device = await BluetoothLEDevice.FromBluetoothAddressAsync(address).AsTask(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Device {BluetoothAddress.Format(address)} is not available.");

        return new WinRtControllerConnection(device);
    }

    public void Dispose()
    {
        _watcher.Received -= OnReceived;
        _scans.Clear();
        StopWatcher();
    }

    private void StopWatcher()
    {
        if (_watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started)
        {
            _watcher.Stop();
        }
    }

    private void OnReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        var sections = args.Advertisement.ManufacturerData
            .Select(section =>
            {
                CryptographicBuffer.CopyToByteArray(section.Data, out var data);
                return new ManufacturerSection(section.CompanyId, data ?? []);
            })
            .ToList();

        var name = string.IsNullOrEmpty(args.Advertisement.LocalName) ? null : args.Advertisement.LocalName;
        AdvertisementReceived?.Invoke(this, new RawAdvertisement(args.BluetoothAddress, args.RawSignalStrengthInDBm, name, sections));
    }
}
