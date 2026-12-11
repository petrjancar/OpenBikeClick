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
    private readonly ScanSwitch _scans;

    public WinRtControllerTransport()
    {
        _scans = new ScanSwitch(new Watcher(_watcher));
        _watcher.Received += OnReceived;
        _watcher.Stopped += OnStopped;
    }

    public event EventHandler<RawAdvertisement>? AdvertisementReceived;

    public void StartScanning() => _scans.Start();

    public void StopScanning() => _scans.Stop();

    public async Task<IControllerConnection> ConnectAsync(ulong address, CancellationToken cancellationToken)
    {
        var device = await BluetoothLEDevice.FromBluetoothAddressAsync(address).AsTask(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Device {BluetoothAddress.Format(address)} is not available.");

        return new WinRtControllerConnection(device);
    }

    public void Dispose()
    {
        _watcher.Received -= OnReceived;
        _watcher.Stopped -= OnStopped;
        _scans.Clear();
    }

    private void OnStopped(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementWatcherStoppedEventArgs args) =>
        _scans.OnWatcherStopped(args.Error != BluetoothError.Success);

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

    private sealed class Watcher(BluetoothLEAdvertisementWatcher watcher) : IScanWatcher
    {
        public WatcherState State => watcher.Status switch
        {
            BluetoothLEAdvertisementWatcherStatus.Started => WatcherState.Started,
            BluetoothLEAdvertisementWatcherStatus.Stopping => WatcherState.Stopping,
            _ => WatcherState.Stopped,
        };

        public void Start() => watcher.Start();

        public void Stop() => watcher.Stop();
    }
}
