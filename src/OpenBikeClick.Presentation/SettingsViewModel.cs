using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The Settings page: the keep running and start with Windows switches, the raw BLE dump switch, the log folder, the update switches, the version
/// and the repository link (FR-14, winui-app design D8, about-link design D1, update-notice design D6, tray-icon design D1,
/// start-with-windows design D2).
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    /// <summary>The project's repository, shown as the link text in About.</summary>
    public string RepositoryAddress { get; } = "github.com/petrjancar/OpenBikeClick";

    private readonly SettingsService _settings;
    private readonly ActivityLog _log;
    private readonly StartupSwitch _startup;
    private bool _startWithWindows;

    public SettingsViewModel(SettingsService settings, ActivityLog log, string logFolder, string version, IAppActions actions, StartupSwitch startup)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(logFolder);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(startup);
        _settings = settings;
        _log = log;
        _startup = startup;
        _startWithWindows = startup.IsOn;
        LogFolder = logFolder;
        Version = version;
        OpenLogFolderCommand = new RelayCommand(() => actions.OpenFolder(LogFolder));
        OpenRepositoryCommand = new RelayCommand(() => actions.OpenWebPage(new Uri($"https://{RepositoryAddress}")));
        _log.RawDump = settings.Current.RawDump;
    }

    /// <summary>Keeping the app running when its window is closed: saved at once and applied without a restart.</summary>
    public bool KeepRunningWhenClosed
    {
        get => _settings.Current.KeepRunningWhenClosed;
        set
        {
            if (value != KeepRunningWhenClosed)
            {
                _settings.Update(s => s with { KeepRunningWhenClosed = value });
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Starting the app when the user signs in: Windows keeps it, not the settings file.</summary>
    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (value != _startWithWindows)
            {
                // Read back, and reported also when nothing changed, so that a refused change puts the switch back.
                _startup.Set(value);
                _startWithWindows = _startup.IsOn;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Takes over what the user changed in Windows Settings since the page was last shown.</summary>
    public void Refresh() => SetProperty(ref _startWithWindows, _startup.IsOn, nameof(StartWithWindows));

    /// <summary>The raw BLE dump switch: saved at once and applied without a restart.</summary>
    public bool RawDump
    {
        get => _settings.Current.RawDump;
        set
        {
            if (value == RawDump)
            {
                return;
            }

            _settings.Update(s => s with { RawDump = value });
            _log.RawDump = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Checking for updates at startup: saved at once, used from the next start.</summary>
    public bool CheckForUpdates
    {
        get => _settings.Current.CheckForUpdates;
        set
        {
            if (value != CheckForUpdates)
            {
                _settings.Update(s => s with { CheckForUpdates = value });
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Including pre-releases in the check: saved at once, used from the next start.</summary>
    public bool IncludePrereleases
    {
        get => _settings.Current.IncludePrereleases;
        set
        {
            if (value != IncludePrereleases)
            {
                _settings.Update(s => s with { IncludePrereleases = value });
                OnPropertyChanged();
            }
        }
    }

    public string LogFolder { get; }

    public string Version { get; }

    public IRelayCommand OpenLogFolderCommand { get; }

    public IRelayCommand OpenRepositoryCommand { get; }
}
