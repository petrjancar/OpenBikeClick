using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace OpenBikeClick.App;

public partial class App : Application
{
    private readonly AppInstance _instance;
    private MainWindow? _window;
    private AppServices? _services;
    private NotificationAreaIcon? _icon;

    public App(AppInstance instance)
    {
        _instance = instance;
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _icon = new NotificationAreaIcon(MainWindow.IconPath);
        _services = AppServices.Create(_window.DispatcherQueue, new AppActions(_window), _icon);
        _window.Attach(_services);
        _window.Closed += OnClosed;
        _instance.Activated += (_, _) => _window.DispatcherQueue.TryEnqueue(_window.BringToFront);
        _services.NotificationArea.Start();
        if (!_services.NotificationArea.ShouldStartHidden(Program.StartedByWindows))
        {
            _window.Activate();
        }

        try
        {
            await _services.StartAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _services.Log.Add(new Core.Logging.ActivityEntry(DateTimeOffset.UtcNow, Core.Logging.ActivityKind.Error, "Could not start", exception.Message));
        }
    }

    /// <summary>
    /// Stops the runtime and ends the process. Runs when the window has really closed, not when closing only hid it.
    /// </summary>
    private void OnClosed(object sender, WindowEventArgs args)
    {
        if (_services is { } services)
        {
            _services = null;

            // Here and not with the other services, because the icon belongs to this thread.
            services.NotificationArea.Dispose();
            _icon?.Dispose();
            Task.Run(async () => await services.DisposeAsync().ConfigureAwait(false)).Wait(TimeSpan.FromSeconds(5));
        }

        Exit();
    }
}
