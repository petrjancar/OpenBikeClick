using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Settings;

namespace OpenBikeClick.Presentation;

/// <summary>A right-hand Click V2 in the device list.</summary>
public sealed class DeviceItem(ulong address, string name) : ObservableObject
{
    private short? _rssi;
    private bool _isSaved;
    private bool _isConnected;
    private bool _isConnecting;

    public ulong Address { get; } = address;

    public string AddressText { get; } = BluetoothAddress.Format(address);

    public string Name { get; } = name;

    public string Title => DevicesViewModel.ControllerUnit;

    /// <summary>The signal strength of the last advertisement, or <c>null</c> when not seen in this scan.</summary>
    public short? Rssi
    {
        get => _rssi;
        set
        {
            if (SetProperty(ref _rssi, value))
            {
                OnPropertyChanged(nameof(RssiText));
            }
        }
    }

    public string RssiText => _rssi is { } r ? string.Create(CultureInfo.InvariantCulture, $"{r} dBm") : "";

    /// <summary>The remembered controller, marked "Saved".</summary>
    public bool IsSaved
    {
        get => _isSaved;
        set
        {
            if (SetProperty(ref _isSaved, value))
            {
                OnPropertyChanged(nameof(CanConnect));
            }
        }
    }

    /// <summary>Connect is offered for any controller but the remembered one, which the app connects by itself.</summary>
    public bool CanConnect => !_isSaved;

    /// <summary>The remembered controller while its link is being set up.</summary>
    public bool IsConnecting
    {
        get => _isConnecting;
        set => SetProperty(ref _isConnecting, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        set => SetProperty(ref _isConnected, value);
    }
}

/// <summary>
/// The Devices page (FR-24, winui-app design D8): a 30 s scan that lists only right-hand Click V2 units, the
/// remembered one marked, and Connect and Forget.
/// </summary>
public sealed class DevicesViewModel : ObservableObject, IDisposable
{
    public const string ControllerUnit = StatusViewModel.ControllerUnit;
    public const string PairingHint = "Only the right-hand Zwift Click V2 is listed. Connect it here only: do not pair it in Windows, MyWhoosh, Zwift or Zwift Companion.";
    public const string EmptyTitle = "No controllers found yet";
    public const string EmptyMessage = "Press any button on your Zwift Click V2 to wake it. It shows up here within a few seconds.";
    public static readonly TimeSpan ScanDuration = TimeSpan.FromSeconds(30);

    private readonly IBridgeRuntime _runtime;
    private readonly SettingsService _settings;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private ControllerScanner? _scanner;
    private ITimer? _scanTimer;
    private bool _isScanning;

    public DevicesViewModel(IBridgeRuntime runtime, SettingsService settings, IUiDispatcher dispatcher, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(time);
        _runtime = runtime;
        _settings = settings;
        _dispatcher = dispatcher;
        _time = time;
        ScanCommand = new RelayCommand(StartScan, () => !IsScanning);
        ConnectCommand = new AsyncRelayCommand<DeviceItem>(ConnectAsync);
        ForgetCommand = new AsyncRelayCommand<DeviceItem>(ForgetAsync);
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));

        if (settings.Current.Controller is { } saved)
        {
            Items.Add(new DeviceItem(saved.Address, saved.Name));
        }

        RefreshMarks();
        runtime.Event += (_, _) => dispatcher.Post(RefreshMarks);
    }

    public ObservableCollection<DeviceItem> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                ScanCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public IRelayCommand ScanCommand { get; }

    public IAsyncRelayCommand<DeviceItem> ConnectCommand { get; }

    public IAsyncRelayCommand<DeviceItem> ForgetCommand { get; }

    public void Dispose() => StopScan();

    /// <summary>Starts a scan unless one is running; it stops by itself after <see cref="ScanDuration"/>.</summary>
    public void StartScan()
    {
        if (IsScanning)
        {
            return;
        }

        foreach (var item in Items)
        {
            item.Rssi = null;
        }

        IsScanning = true;
        _scanner = new ControllerScanner(_runtime.Transport, _time);
        _scanner.ControllerSeen += OnControllerSeen;
        _scanTimer = _time.CreateTimer(_ => _dispatcher.Post(StopScan), null, ScanDuration, Timeout.InfiniteTimeSpan);
        _scanner.Start();
    }

    /// <summary>Stops the scan; the reconnect loop keeps its own scan (design D3).</summary>
    public void StopScan()
    {
        _scanTimer?.Dispose();
        _scanTimer = null;
        if (_scanner is { } scanner)
        {
            scanner.ControllerSeen -= OnControllerSeen;
            scanner.Stop();
            _scanner = null;
        }

        IsScanning = false;
    }

    private void OnControllerSeen(object? sender, DiscoveredController controller)
    {
        if (controller.Identity.IsSupported)
        {
            _dispatcher.Post(() => AddOrUpdate(controller));
        }
    }

    private void AddOrUpdate(DiscoveredController controller)
    {
        if (!IsScanning)
        {
            return;
        }

        var item = Items.FirstOrDefault(i => i.Address == controller.Address);
        if (item is null)
        {
            item = new DeviceItem(controller.Address, controller.LocalName ?? "Zwift Click");
            Items.Add(item);
            RefreshMarks();
        }

        item.Rssi = controller.Rssi;
    }

    /// <summary>Remembers <paramref name="item"/> and connects it; any other controller is disconnected first (FR-8).</summary>
    private async Task ConnectAsync(DeviceItem? item)
    {
        if (item is null)
        {
            return;
        }

        _settings.Update(s => s with { Controller = new RememberedController(item.Address, ControllerModel.ClickV2, ControllerSide.Right, item.Name) });
        RefreshMarks();
        await _runtime.SetTargetAsync(item.Address).ConfigureAwait(true);
        RefreshMarks();
    }

    /// <summary>Forgets the remembered controller and closes its link.</summary>
    private async Task ForgetAsync(DeviceItem? item)
    {
        if (item is null || _settings.Current.Controller?.Address != item.Address)
        {
            return;
        }

        _settings.Update(s => s with { Controller = null });
        if (item.Rssi is null)
        {
            Items.Remove(item);
        }

        RefreshMarks();
        await _runtime.SetTargetAsync(null).ConfigureAwait(true);
        RefreshMarks();
    }

    private void RefreshMarks()
    {
        var saved = _settings.Current.Controller?.Address;
        var connected = _runtime.LinkState is ControllerLinkState.Ready or ControllerLinkState.HandshakeFailed ? _runtime.Target : null;
        var connecting = _runtime.LinkState == ControllerLinkState.Connecting ? _runtime.Target : null;
        foreach (var item in Items)
        {
            item.IsSaved = item.Address == saved;
            item.IsConnected = item.Address == connected;
            item.IsConnecting = item.Address == connecting && item.Address == saved;
        }
    }
}
