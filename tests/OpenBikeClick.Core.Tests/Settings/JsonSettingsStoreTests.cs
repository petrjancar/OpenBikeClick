using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Settings;

namespace OpenBikeClick.Core.Tests.Settings;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private static readonly RememberedController Right = new(0xF4C4593F0994, ControllerModel.ClickV2, ControllerSide.Right, "Zwift Click");

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "obc-settings-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_gives_defaults_without_a_warning()
    {
        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(AppSettings.Default, load.Settings);
        Assert.Null(load.Warning);
    }

    [Fact]
    public void Save_creates_the_folder_and_round_trips()
    {
        var store = new JsonSettingsStore(_folder);

        store.Save(new AppSettings(Right, RawDump: true));
        var load = new JsonSettingsStore(_folder).Load();

        Assert.True(File.Exists(Path.Combine(_folder, "settings.json")));
        Assert.Equal(new AppSettings(Right, true), load.Settings);
        Assert.Null(load.Warning);
        Assert.Contains("\"address\": \"F4:C4:59:3F:09:94\"", File.ReadAllText(store.FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Update_switches_round_trip()
    {
        var store = new JsonSettingsStore(_folder);

        store.Save(new AppSettings(Right, RawDump: false, CheckForUpdates: false, IncludePrereleases: true));
        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, false, CheckForUpdates: false, IncludePrereleases: true), load.Settings);
        var text = File.ReadAllText(store.FilePath);
        Assert.Contains("\"checkForUpdates\": false", text, StringComparison.Ordinal);
        Assert.Contains("\"includePrereleases\": true", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Defaults_check_for_updates_without_pre_releases()
    {
        Assert.True(AppSettings.Default.CheckForUpdates);
        Assert.False(AppSettings.Default.IncludePrereleases);
    }

    [Fact]
    public void Older_file_without_update_switches_reads_with_their_defaults()
    {
        Write("""{ "controller": { "address": "F4:C4:59:3F:09:94", "model": "ClickV2", "side": "Right", "name": "Zwift Click" }, "rawDump": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, RawDump: true, CheckForUpdates: true, IncludePrereleases: false), load.Settings);
        Assert.Null(load.Warning);
    }

    [Fact]
    public void Update_switches_are_kept_when_the_controller_is_dropped()
    {
        Write("""{ "controller": { "address": "nonsense", "model": "ClickV2", "side": "Right" }, "rawDump": true, "checkForUpdates": false, "includePrereleases": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(null, RawDump: true, CheckForUpdates: false, IncludePrereleases: true), load.Settings);
    }

    [Fact]
    public void Remembered_controller_connects_on_startup_by_default()
    {
        Assert.True(Right.ConnectOnStartup);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Connect_on_startup_round_trips(bool connectOnStartup)
    {
        var store = new JsonSettingsStore(_folder);

        store.Save(new AppSettings(Right with { ConnectOnStartup = connectOnStartup }, RawDump: false));
        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right with { ConnectOnStartup = connectOnStartup }, false), load.Settings);
        Assert.Contains(connectOnStartup ? "\"connectOnStartup\": true" : "\"connectOnStartup\": false", File.ReadAllText(store.FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Older_file_without_connect_on_startup_connects_on_startup()
    {
        Write("""{ "controller": { "address": "F4:C4:59:3F:09:94", "model": "ClickV2", "side": "Right", "name": "Zwift Click" }, "rawDump": true, "checkForUpdates": false, "includePrereleases": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right with { ConnectOnStartup = true }, RawDump: true, CheckForUpdates: false, IncludePrereleases: true), load.Settings);
        Assert.Null(load.Warning);
    }

    [Fact]
    public void Closing_the_window_quits_the_app_by_default()
    {
        Assert.False(AppSettings.Default.KeepRunningWhenClosed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Keep_running_when_closed_round_trips(bool keepRunning)
    {
        var store = new JsonSettingsStore(_folder);

        store.Save(new AppSettings(Right, RawDump: false, KeepRunningWhenClosed: keepRunning));
        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, false, KeepRunningWhenClosed: keepRunning), load.Settings);
        Assert.Contains(keepRunning ? "\"keepRunningWhenClosed\": true" : "\"keepRunningWhenClosed\": false", File.ReadAllText(store.FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Older_file_without_keep_running_reads_it_as_off_and_keeps_the_rest()
    {
        Write("""{ "controller": { "address": "F4:C4:59:3F:09:94", "model": "ClickV2", "side": "Right", "name": "Zwift Click" }, "rawDump": true, "checkForUpdates": false, "includePrereleases": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, RawDump: true, CheckForUpdates: false, IncludePrereleases: true, KeepRunningWhenClosed: false), load.Settings);
        Assert.Null(load.Warning);
    }

    [Theory]
    [InlineData("nonsense", "Right")]
    [InlineData("F4:C4:59:92:51:88", "Left")]
    public void Keep_running_is_kept_when_the_controller_is_dropped(string address, string side)
    {
        Write($$"""{ "controller": { "address": "{{address}}", "model": "ClickV2", "side": "{{side}}" }, "keepRunningWhenClosed": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(null, RawDump: false, KeepRunningWhenClosed: true), load.Settings);
        Assert.NotNull(load.Warning);
    }

    [Fact]
    public void Forgotten_controller_is_saved_as_none()
    {
        var store = new JsonSettingsStore(_folder);
        store.Save(new AppSettings(Right, false));

        store.Save(new AppSettings(null, false));

        Assert.Null(store.Load().Settings.Controller);
    }

    [Fact]
    public void Save_waits_for_a_settings_file_held_open_briefly()
    {
        // Regression: replacing settings.json right after writing it sometimes failed with "Access to the path is denied"
        // while another process (such as a virus scanner) still had it open, and the change was lost at the next start.
        var store = new JsonSettingsStore(_folder);
        store.Save(new AppSettings(Right, false));
        var held = new FileStream(Path.Combine(_folder, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.Read);
        using var release = new Timer(_ => held.Dispose(), null, TimeSpan.FromMilliseconds(150), Timeout.InfiniteTimeSpan);

        store.Save(new AppSettings(null, true));

        Assert.Equal(new AppSettings(null, true), store.Load().Settings);
    }

    [Fact]
    public void Save_fails_when_the_settings_file_stays_held_open()
    {
        var store = new JsonSettingsStore(_folder);
        store.Save(new AppSettings(Right, false));
        using var held = new FileStream(Path.Combine(_folder, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.Read);

        var error = Record.Exception(() => store.Save(new AppSettings(null, true)));

        Assert.True(error is IOException or UnauthorizedAccessException, $"unexpected {error}");
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ not json")]
    [InlineData("[1, 2]")]
    public void Damaged_file_gives_defaults_and_a_warning(string text)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "settings.json"), text);

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(AppSettings.Default, load.Settings);
        Assert.Contains("could not be read", load.Warning, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ClickV2", "Left")]
    [InlineData("ClickV1", "None")]
    [InlineData("Play", "Right")]
    public void Unsupported_controller_is_not_remembered(string model, string side)
    {
        Write($$"""{ "controller": { "address": "F4:C4:59:92:51:88", "model": "{{model}}", "side": "{{side}}", "name": "x" }, "rawDump": true }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(null, true), load.Settings);
        Assert.Contains("not a right-hand Click V2", load.Warning, StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_address_is_not_remembered()
    {
        Write("""{ "controller": { "address": "nonsense", "model": "ClickV2", "side": "Right" } }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Null(load.Settings.Controller);
        Assert.Contains("invalid address", load.Warning, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_fields_are_ignored()
    {
        Write("""{ "theme": "dark", "controller": { "address": "F4:C4:59:3F:09:94", "model": "ClickV2", "side": "Right", "name": "Zwift Click", "colour": 3 }, "rawDump": false }""");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, false), load.Settings);
        Assert.Null(load.Warning);
    }

    [Fact]
    public void Leftover_temp_file_from_an_interrupted_save_is_ignored()
    {
        var store = new JsonSettingsStore(_folder);
        store.Save(new AppSettings(Right, false));
        File.WriteAllText(store.FilePath + ".tmp", "{ \"controller\": nul");

        var load = new JsonSettingsStore(_folder).Load();

        Assert.Equal(new AppSettings(Right, false), load.Settings);
        Assert.Null(load.Warning);
    }

    [Fact]
    public void Save_replaces_a_leftover_temp_file()
    {
        var store = new JsonSettingsStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.FilePath + ".tmp", "garbage");

        store.Save(new AppSettings(null, true));

        Assert.False(File.Exists(store.FilePath + ".tmp"));
        Assert.True(store.Load().Settings.RawDump);
    }

    private void Write(string json)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "settings.json"), json);
    }
}
