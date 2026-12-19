using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Settings;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

public sealed class SettingsViewModelTests
{
    private const string Folder = @"C:\Users\rider\AppData\Local\OpenBikeClick\logs";

    private readonly FakeSettingsStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeStartupEntry _startup = new();
    private readonly RecordingActions _actions = new();
    private readonly ActivityLog _log = new(new RecordingLogger());
    private readonly List<ActivityEntry> _entries = [];

    public SettingsViewModelTests()
    {
        _log.EntryAdded += (_, e) => _entries.Add(e);
    }

    [Fact]
    public void Page_shows_the_saved_switch_the_log_folder_and_the_version()
    {
        var settings = Create(rawDump: true);

        Assert.True(settings.RawDump);
        Assert.True(_log.RawDump);
        Assert.Equal(Folder, settings.LogFolder);
        Assert.Equal("1.0.0", settings.Version);
    }

    [Fact]
    public void Turning_the_raw_dump_on_saves_it_and_logs_the_next_notification()
    {
        var settings = Create(rawDump: false);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.RawDump = true;
        _log.Handle(new RawTrafficEvent(DateTimeOffset.UnixEpoch, new Core.Controllers.RawTrafficRecord(DateTimeOffset.UnixEpoch, Core.Controllers.RawDirection.Notification, "00000002-19ca-4651-86e5-fa29dcdd09d1", [0x23])));

        Assert.Equal(new AppSettings(null, RawDump: true), Assert.Single(_store.Saved));
        Assert.Equal([nameof(SettingsViewModel.RawDump)], changed);
        Assert.Contains(_entries, e => e.Event == "Raw");
    }

    [Fact]
    public void Update_switches_show_the_saved_settings()
    {
        var settings = new SettingsViewModel(
            new SettingsService(_store, new AppSettings(null, false, CheckForUpdates: false, IncludePrereleases: true), _log, _time), _log, Folder, "1.0.0", _actions, Startup());

        Assert.False(settings.CheckForUpdates);
        Assert.True(settings.IncludePrereleases);
    }

    [Fact]
    public void Turning_update_checks_off_saves_it_at_once()
    {
        var settings = Create(rawDump: false);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.CheckForUpdates = false;
        settings.CheckForUpdates = false;

        Assert.Equal(new AppSettings(null, false, CheckForUpdates: false), Assert.Single(_store.Saved));
        Assert.Equal([nameof(SettingsViewModel.CheckForUpdates)], changed);
        Assert.False(settings.CheckForUpdates);
    }

    [Fact]
    public void Including_pre_releases_saves_it_at_once()
    {
        var settings = Create(rawDump: false);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.IncludePrereleases = true;
        settings.IncludePrereleases = true;

        Assert.Equal(new AppSettings(null, false, IncludePrereleases: true), Assert.Single(_store.Saved));
        Assert.Equal([nameof(SettingsViewModel.IncludePrereleases)], changed);
        Assert.True(settings.IncludePrereleases);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Keep_running_when_closed_shows_the_saved_setting(bool saved)
    {
        var settings = new SettingsViewModel(
            new SettingsService(_store, new AppSettings(null, false, KeepRunningWhenClosed: saved), _log, _time), _log, Folder, "1.0.0", _actions, Startup());

        Assert.Equal(saved, settings.KeepRunningWhenClosed);
    }

    [Fact]
    public void Keeping_the_app_running_when_closed_saves_it_at_once()
    {
        var settings = Create(rawDump: false);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.KeepRunningWhenClosed = true;
        settings.KeepRunningWhenClosed = true;

        Assert.Equal(new AppSettings(null, false, KeepRunningWhenClosed: true), Assert.Single(_store.Saved));
        Assert.Equal([nameof(SettingsViewModel.KeepRunningWhenClosed)], changed);
        Assert.True(settings.KeepRunningWhenClosed);
    }

    [Fact]
    public void Start_with_windows_is_off_at_first_and_is_not_kept_in_the_settings()
    {
        var settings = Create(rawDump: false);
        Assert.False(settings.StartWithWindows);
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.StartWithWindows = true;
        settings.StartWithWindows = true;

        Assert.True(settings.StartWithWindows);
        Assert.NotNull(_startup.Command);
        Assert.Equal([nameof(SettingsViewModel.StartWithWindows)], changed);
        Assert.Empty(_store.Saved);

        settings.StartWithWindows = false;

        Assert.False(settings.StartWithWindows);
        Assert.Null(_startup.Command);
    }

    [Fact]
    public void Refreshing_picks_up_a_change_made_in_windows()
    {
        var settings = Create(rawDump: false);
        settings.StartWithWindows = true;
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.Refresh();
        Assert.Empty(changed);

        _startup.Approval = [3, 0, 0, 0];
        settings.Refresh();

        Assert.False(settings.StartWithWindows);
        Assert.Equal([nameof(SettingsViewModel.StartWithWindows)], changed);
    }

    [Fact]
    public void Refused_start_with_windows_puts_the_switch_back()
    {
        var settings = Create(rawDump: false);
        _startup.Refusal = new UnauthorizedAccessException("denied");
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.StartWithWindows = true;

        Assert.False(settings.StartWithWindows);
        Assert.Equal([nameof(SettingsViewModel.StartWithWindows)], changed);
        Assert.Contains(_entries, e => e is { Kind: ActivityKind.Warning, Event: "Start with Windows could not be changed" });
    }

    [Fact]
    public void Setting_the_same_value_saves_nothing()
    {
        var settings = Create(rawDump: false);

        settings.RawDump = false;

        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void Failed_save_is_logged_and_the_switch_still_applies()
    {
        var settings = Create(rawDump: false);
        _store.SaveFailure = new IOException("disk full");

        settings.RawDump = true;

        Assert.True(settings.RawDump);
        Assert.True(_log.RawDump);
        Assert.Contains(_entries, e => e is { Kind: ActivityKind.Warning, Event: "Settings could not be saved", Details: "disk full" });
    }

    [Fact]
    public void Open_log_folder_asks_the_shell()
    {
        Create(rawDump: false).OpenLogFolderCommand.Execute(null);

        Assert.Equal([$"folder {Folder}"], _actions.Calls);
    }

    [Fact]
    public void Repository_link_opens_the_project_page()
    {
        Create(rawDump: false).OpenRepositoryCommand.Execute(null);

        Assert.Equal(["web https://github.com/petrjancar/OpenBikeClick"], _actions.Calls);
    }

    [Fact]
    public void Repository_link_text_is_the_address_it_opens()
    {
        var settings = Create(rawDump: false);

        settings.OpenRepositoryCommand.Execute(null);

        Assert.Equal("github.com/petrjancar/OpenBikeClick", settings.RepositoryAddress);
        Assert.Equal([$"web https://{settings.RepositoryAddress}"], _actions.Calls);
    }

    private StartupSwitch Startup() => new(_startup, @"C:\OpenBikeClick\OpenBikeClick.exe", _log, _time);

    private SettingsViewModel Create(bool rawDump) =>
        new(new SettingsService(_store, new AppSettings(null, rawDump), _log, _time), _log, Folder, "1.0.0", _actions, Startup());
}
