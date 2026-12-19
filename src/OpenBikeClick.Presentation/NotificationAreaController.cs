namespace OpenBikeClick.Presentation;

/// <summary>
/// Shows the notification area icon while "Keep running when the window is closed" is on, and decides whether closing
/// the window hides it or quits the app (tray-icon design D2). The app never runs without a window and without an icon.
/// </summary>
public sealed class NotificationAreaController : IDisposable
{
    private readonly INotificationAreaIcon _icon;
    private readonly SettingsService _settings;
    private readonly IAppActions _actions;
    private readonly IUiDispatcher _dispatcher;
    private bool _wanted;
    private bool _disposed;

    public NotificationAreaController(INotificationAreaIcon icon, SettingsService settings, IAppActions actions, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _icon = icon;
        _settings = settings;
        _actions = actions;
        _dispatcher = dispatcher;
    }

    /// <summary>Shows the icon when the setting is on, and follows the setting from then on.</summary>
    public void Start()
    {
        _settings.Changed += OnSettingsChanged;
        _icon.OpenRequested += OnOpenRequested;
        _icon.QuitRequested += OnQuitRequested;
        Apply();
    }

    /// <summary>
    /// Whether closing the window should only hide it. Asks for the icon again, so a window is never hidden without one.
    /// </summary>
    public bool ShouldHideOnClose() => !_disposed && _settings.Current.KeepRunningWhenClosed && _icon.Show();

    /// <summary>
    /// Whether the app shows only its icon after it has started: when Windows started it and closing the window would
    /// hide it too (start-with-windows design D3).
    /// </summary>
    public bool ShouldStartHidden(bool startedByWindows) => startedByWindows && ShouldHideOnClose();

    /// <summary>Removes the icon; on the UI thread.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.Changed -= OnSettingsChanged;
        _icon.OpenRequested -= OnOpenRequested;
        _icon.QuitRequested -= OnQuitRequested;
        _icon.Hide();
    }

    private void Apply()
    {
        var wanted = _settings.Current.KeepRunningWhenClosed;
        if (_disposed || wanted == _wanted)
        {
            return;
        }

        _wanted = wanted;
        if (wanted)
        {
            _icon.Show();
        }
        else
        {
            _icon.Hide();
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => _dispatcher.Post(Apply);

    // Posted, so that the icon's menu and window procedure have returned before the app acts, above all before it quits.
    private void OnOpenRequested(object? sender, EventArgs e) => _dispatcher.Post(_actions.ShowWindow);

    private void OnQuitRequested(object? sender, EventArgs e) => _dispatcher.Post(_actions.Quit);
}
