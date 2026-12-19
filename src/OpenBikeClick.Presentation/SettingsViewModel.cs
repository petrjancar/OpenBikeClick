using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The Settings page: the keep running switch, the raw BLE dump switch, the log folder, the update switches, the version
/// and the repository link (FR-14, winui-app design D8, about-link design D1, update-notice design D6, tray-icon design D1).
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    /// <summary>The project's repository, shown as the link text in About.</summary>
    public string RepositoryAddress { get; } = "github.com/petrjancar/OpenBikeClick";

    private readonly SettingsService _settings;
    private readonly ActivityLog _log;

    public SettingsViewModel(SettingsService settings, ActivityLog log, string logFolder, string version, IAppActions actions)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(logFolder);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(actions);
        _settings = settings;
        _log = log;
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
