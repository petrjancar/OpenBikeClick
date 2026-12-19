using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using ActivityKind = OpenBikeClick.Core.Logging.ActivityKind;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.System.Power;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Controllers.WinRt;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Obc.Windows;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Settings;
using OpenBikeClick.Core.Updates;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>The composition root (design D9): logging, settings, the Windows adapters, the runtime and the view models.</summary>
internal sealed class AppServices : IAsyncDisposable
{
    private readonly IHost _host;
    private readonly CancellationTokenSource _stopping = new();

    private AppServices(IHost host)
    {
        _host = host;
    }

    public static string DataFolder => JsonSettingsStore.DefaultFolder;

    public static string LogFolder => Path.Combine(DataFolder, "logs");

    /// <summary>The version shown on the Settings page: the informational version without the build metadata.</summary>
    public static string Version =>
        (typeof(AppServices).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0").Split('+')[0];

    public BridgeRuntime Runtime => _host.Services.GetRequiredService<BridgeRuntime>();

    public StatusViewModel Status => _host.Services.GetRequiredService<StatusViewModel>();

    public DevicesViewModel Devices => _host.Services.GetRequiredService<DevicesViewModel>();

    public ButtonsViewModel Buttons => _host.Services.GetRequiredService<ButtonsViewModel>();

    public SettingsViewModel Settings => _host.Services.GetRequiredService<SettingsViewModel>();

    public ActivityLog Log => _host.Services.GetRequiredService<ActivityLog>();

    public SettingsService SettingsService => _host.Services.GetRequiredService<SettingsService>();

    public NotificationAreaController NotificationArea => _host.Services.GetRequiredService<NotificationAreaController>();

    public UpdateNoticeViewModel UpdateNotice => _host.Services.GetRequiredService<UpdateNoticeViewModel>();

    private UpdateService Updates => _host.Services.GetRequiredService<UpdateService>();

    private ILogger UpdateLogger => _host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("OpenBikeClick.Updates");

    public static AppServices Create(DispatcherQueue dispatcher, IAppActions actions, INotificationAreaIcon icon)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.AddProvider(new RollingFileLoggerProvider(LogFolder, TimeProvider.System));

        var services = builder.Services;
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IUiDispatcher>(new QueueDispatcher(dispatcher));
        services.AddSingleton(actions);
        services.AddSingleton(icon);
        services.AddSingleton<NotificationAreaController>();
        services.AddSingleton<ISettingsStore>(new JsonSettingsStore(DataFolder));
        services.AddSingleton<IControllerTransport, WinRtControllerTransport>();
        services.AddSingleton<IBluetoothAdapterMonitor, WinRtBluetoothAdapterMonitor>();
        services.AddSingleton<IPowerEvents, WindowsPowerEvents>();
        services.AddSingleton(sp => new BridgeRuntime(
            sp.GetRequiredService<IControllerTransport>(),
            sp.GetRequiredService<IBluetoothAdapterMonitor>(),
            sp.GetRequiredService<IPowerEvents>(),
            () => new ObcServer(new TcpObcListener(), new DnsServiceAdvertiser(), new ObcServerOptions { DeviceId = ObcDeviceId.ForThisPc() }, TimeProvider.System),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IBridgeRuntime>(sp => sp.GetRequiredService<BridgeRuntime>());
        services.AddSingleton(sp => new ActivityLog(sp.GetRequiredService<ILoggerFactory>().CreateLogger("OpenBikeClick")));
        services.AddSingleton(sp =>
        {
            var list = new ActivityList();
            list.Attach(sp.GetRequiredService<ActivityLog>(), sp.GetRequiredService<IUiDispatcher>());
            return list;
        });
        services.AddSingleton(sp =>
        {
            var log = sp.GetRequiredService<ActivityLog>();
            var time = sp.GetRequiredService<TimeProvider>();
            var load = sp.GetRequiredService<ISettingsStore>().Load();
            if (load.Warning is { } warning)
            {
                log.Add(new ActivityEntry(time.GetUtcNow(), ActivityKind.Warning, "Settings not used", warning));
            }

            return new SettingsService(sp.GetRequiredService<ISettingsStore>(), load.Settings, log, time);
        });
        services.AddSingleton<IMyWhooshApp>(sp => new MyWhooshApp(sp.GetRequiredService<ILoggerFactory>().CreateLogger("OpenBikeClick.MyWhoosh")));
        services.AddSingleton<StatusViewModel>();
        services.AddSingleton<DevicesViewModel>();
        services.AddSingleton(new ButtonsViewModel());
        // One request per start to the GitHub Releases API (update-notice design D2, D3); the client uses the system proxy.
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
        services.AddSingleton<IReleaseFeed>(sp => new GitHubReleaseFeed(sp.GetRequiredService<HttpClient>(), Version));
        services.AddSingleton<UpdateNoticeViewModel>();
        services.AddSingleton(sp => new UpdateService(
            sp.GetRequiredService<SettingsService>(),
            sp.GetRequiredService<IReleaseFeed>(),
            sp.GetRequiredService<UpdateNoticeViewModel>(),
            sp.GetRequiredService<IUiDispatcher>(),
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("OpenBikeClick.Updates")));
        services.AddSingleton<IStartupEntry, RegistryStartupEntry>();
        services.AddSingleton(sp => new StartupSwitch(
            sp.GetRequiredService<IStartupEntry>(),
            Environment.ProcessPath ?? throw new InvalidOperationException("The app's own path is not known."),
            sp.GetRequiredService<ActivityLog>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton(sp => new SettingsViewModel(
            sp.GetRequiredService<SettingsService>(), sp.GetRequiredService<ActivityLog>(), LogFolder, Version, sp.GetRequiredService<IAppActions>(), sp.GetRequiredService<StartupSwitch>()));

        var app = new AppServices(builder.Build());
        app.Log.Attach(app.Runtime);
        return app;
    }

    /// <summary>Starts the update check in the background, the server, and connects the remembered controller.</summary>
    public async Task StartAsync()
    {
        Log.Add(new ActivityEntry(TimeProvider.System.GetUtcNow(), ActivityKind.Info, "OpenBikeClick started", $"Version {Version}"));
        _ = Settings;
        if (UpdateService.VersionToCompare(Version, Environment.GetCommandLineArgs().Skip(1).ToArray(), UpdateLogger) is { } current)
        {
            var updates = Updates;
            var stopping = _stopping.Token;
            _ = Task.Run(() => updates.CheckAsync(current, stopping), stopping);
        }

        // With "Connect when the app starts" cleared the runtime waits for Connect (manual-connect design D2).
        var controller = SettingsService.Current.Controller;
        await Runtime.StartAsync(controller?.Address, waitForUser: controller is { ConnectOnStartup: false }, CancellationToken.None).ConfigureAwait(true);
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync().ConfigureAwait(false);
        _stopping.Dispose();
        Devices.Dispose();
        await Runtime.DisposeAsync().ConfigureAwait(false);
        Log.Add(new ActivityEntry(TimeProvider.System.GetUtcNow(), ActivityKind.Info, "OpenBikeClick stopped", ""));
        _host.Dispose();
    }

    /// <summary>Runs view model updates on the window's thread, in order.</summary>
    private sealed class QueueDispatcher(DispatcherQueue queue) : IUiDispatcher
    {
        public void Post(Action action) => queue.TryEnqueue(() => action());
    }

    /// <summary>Windows sleep and resume through the Windows App SDK (design D5).</summary>
    private sealed class WindowsPowerEvents : IPowerEvents, IDisposable
    {
        public WindowsPowerEvents()
        {
            PowerManager.SystemSuspendStatusChanged += OnChanged;
        }

        public event EventHandler? Suspending;

        public event EventHandler? Resumed;

        public void Dispose() => PowerManager.SystemSuspendStatusChanged -= OnChanged;

        private void OnChanged(object? sender, object e)
        {
            switch (PowerManager.SystemSuspendStatus)
            {
                case SystemSuspendStatus.Entering:
                    Suspending?.Invoke(this, EventArgs.Empty);
                    break;
                case SystemSuspendStatus.AutoResume or SystemSuspendStatus.ManualResume:
                    Resumed?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }
    }
}

/// <summary>Opens Windows Settings and File Explorer, and switches pages.</summary>
internal sealed class AppActions(MainWindow window) : IAppActions
{
    public void OpenBluetoothSettings() => _ = Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:bluetooth"));

    public void ShowDevices() => window.ShowPage(MainWindow.DevicesTag);

    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        using var _ = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    public void OpenWebPage(Uri address) => _ = Windows.System.Launcher.LaunchUriAsync(address);

    public void ShowWindow() => window.BringToFront();

    public void Quit() => window.Quit();
}
