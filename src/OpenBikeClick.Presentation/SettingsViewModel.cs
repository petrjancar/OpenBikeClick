using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation;

/// <summary>The Settings page: the raw BLE dump switch, the log folder and the version (FR-14, winui-app design D8).</summary>
public sealed class SettingsViewModel : ObservableObject
{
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
        _log.RawDump = settings.Current.RawDump;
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

    public string LogFolder { get; }

    public string Version { get; }

    public IRelayCommand OpenLogFolderCommand { get; }
}
