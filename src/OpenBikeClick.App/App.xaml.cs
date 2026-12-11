using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace OpenBikeClick.App;

public partial class App : Application
{
    private readonly AppInstance _instance;
    private MainWindow? _window;
    private AppServices? _services;

    public App(AppInstance instance)
    {
        _instance = instance;
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _services = AppServices.Create(_window.DispatcherQueue, new AppActions(_window));
        _window.Attach(_services);
        _window.Closed += OnClosed;
        _instance.Activated += (_, _) => _window.DispatcherQueue.TryEnqueue(_window.BringToFront);
        _window.Activate();

        try
        {
            await _services.StartAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _services.Log.Add(new Core.Logging.ActivityEntry(DateTimeOffset.UtcNow, Core.Logging.ActivityKind.Error, "Could not start", exception.Message));
        }
    }

    /// <summary>Closing the window stops the runtime and ends the process.</summary>
    private void OnClosed(object sender, WindowEventArgs args)
    {
        if (_services is { } services)
        {
            _services = null;
            Task.Run(async () => await services.DisposeAsync().ConfigureAwait(false)).Wait(TimeSpan.FromSeconds(5));
        }

        Exit();
    }
}
