using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Settings;
using OpenBikeClick.Core.Tests.TestSupport;
using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Presentation.Tests;

public sealed class UpdateServiceTests
{
    private static readonly SemanticVersion Running = SemanticVersion.Parse("0.4.1");

    private readonly FakeSettingsStore _store = new();
    private readonly FakeFeed _feed = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly RecordingLogger _logger = new();
    private readonly UpdateNoticeViewModel _notice = new(new RecordingActions());

    private static ReleaseInfo Release(string tag, bool prerelease = false) =>
        new(tag, prerelease, false, new Uri($"https://github.com/petrjancar/OpenBikeClick/releases/tag/{tag}"));

    private UpdateService Create(AppSettings settings, out SettingsService service)
    {
        service = new SettingsService(_store, settings, new ActivityLog(new RecordingLogger()), new FakeTimeProvider());
        return new UpdateService(service, _feed, _notice, _dispatcher, _logger);
    }

    private UpdateService Create(AppSettings settings) => Create(settings, out _);

    [Fact]
    public async Task Checks_off_asks_nobody()
    {
        await Create(AppSettings.Default with { CheckForUpdates = false }).CheckAsync(Running, TestContext.Current.CancellationToken);

        Assert.Equal(0, _feed.Calls);
        Assert.Equal(0, _dispatcher.Pending);
        Assert.Contains(_logger.Entries, e => e.Message == "Update check skipped (turned off).");
    }

    [Fact]
    public async Task Newer_release_is_shown_on_the_ui_thread()
    {
        _feed.Releases = [Release("v0.5.0"), Release("v0.4.1")];

        await Create(AppSettings.Default).CheckAsync(Running, TestContext.Current.CancellationToken);

        Assert.False(_notice.IsOpen);
        _dispatcher.RunAll();
        Assert.True(_notice.IsOpen);
        Assert.Equal("OpenBikeClick 0.5.0 is available.", _notice.Message);
        Assert.Equal(1, _feed.Calls);
        Assert.Contains(_logger.Entries, e => e.Message == "Update check: 0.5.0 is available.");
    }

    [Fact]
    public async Task Up_to_date_shows_nothing()
    {
        _feed.Releases = [Release("v0.4.1"), Release("v0.5.0-beta.1", prerelease: true)];

        await Create(AppSettings.Default).CheckAsync(Running, TestContext.Current.CancellationToken);

        Assert.Equal(0, _dispatcher.Pending);
        Assert.Contains(_logger.Entries, e => e.Message == "Update check: 0.4.1 is up to date (2 releases, pre-releases ignored).");
    }

    [Fact]
    public async Task Pre_releases_follow_the_switch()
    {
        _feed.Releases = [Release("v0.5.0-beta.1", prerelease: true)];

        await Create(AppSettings.Default with { IncludePrereleases = true }).CheckAsync(Running, TestContext.Current.CancellationToken);
        _dispatcher.RunAll();

        Assert.Equal("OpenBikeClick 0.5.0-beta.1 is available. This is a pre-release.", _notice.Message);
        Assert.Contains(_logger.Entries, e => e.Message == "Update check: 0.5.0-beta.1 (pre-release) is available.");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("timeout")]
    [InlineData("json")]
    public async Task Failure_shows_nothing_and_is_logged(string kind)
    {
        _feed.Failure = kind switch
        {
            "http" => new HttpRequestException("GitHub answered 403 Forbidden."),
            "timeout" => new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 10 seconds elapsing."),
            _ => new System.Text.Json.JsonException("Expected a JSON array of releases."),
        };

        await Create(AppSettings.Default).CheckAsync(Running, TestContext.Current.CancellationToken);

        Assert.Equal(0, _dispatcher.Pending);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.StartsWith($"Update check failed: {_feed.Failure.GetType().Name}: ", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancelled_check_passes_the_cancellation_on()
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        _feed.Failure = new OperationCanceledException(cancel.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(AppSettings.Default).CheckAsync(Running, cancel.Token));
    }

    [Fact]
    public async Task Switches_are_read_when_the_check_starts()
    {
        _feed.Releases = [Release("v0.5.0-beta.1", prerelease: true)];
        var updates = Create(AppSettings.Default, out var settings);
        _feed.WhenAsked = () => settings.Update(s => s with { IncludePrereleases = true });

        await updates.CheckAsync(Running, TestContext.Current.CancellationToken);

        Assert.Equal(0, _dispatcher.Pending);
    }

    [Fact]
    public async Task Compares_with_the_version_it_is_given()
    {
        _feed.Releases = [Release("v0.4.0")];

        await Create(AppSettings.Default).CheckAsync(SemanticVersion.Parse("0.3.0"), TestContext.Current.CancellationToken);
        _dispatcher.RunAll();

        Assert.Equal("OpenBikeClick 0.4.0 is available.", _notice.Message);
    }

    [Theory]
    [InlineData("", "0.4.1-dev")]
    [InlineData("--pretend-version 0.3.0", "0.3.0")]
    [InlineData("--other --pretend-version v0.5.0-beta.1", "0.5.0-beta.1")]
    public void Version_to_compare_takes_the_pretend_version(string args, string expected)
    {
        Assert.Equal(expected, UpdateService.VersionToCompare("0.4.1-dev", Split(args), _logger)?.ToString());
        Assert.Empty(_logger.Entries);
    }

    [Theory]
    [InlineData("--pretend-version")]
    [InlineData("--pretend-version soon")]
    public void Invalid_pretend_version_is_logged_and_ignored(string args)
    {
        Assert.Equal("0.4.1-dev", UpdateService.VersionToCompare("0.4.1-dev", Split(args), _logger)?.ToString());
        Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Warning && e.Message.StartsWith("--pretend-version ignored", StringComparison.Ordinal));
    }

    [Fact]
    public void Unreadable_running_version_skips_the_check()
    {
        Assert.Null(UpdateService.VersionToCompare("unknown", [], _logger));
        Assert.Contains(_logger.Entries, e => e.Message == "Update check skipped: the app's version 'unknown' is not a Semantic Version.");
    }

    private static string[] Split(string args) => args.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private sealed class FakeFeed : IReleaseFeed
    {
        public IReadOnlyList<ReleaseInfo> Releases { get; set; } = [];

        public Exception? Failure { get; set; }

        public Action? WhenAsked { get; set; }

        public int Calls { get; private set; }

        public Task<IReadOnlyList<ReleaseInfo>> GetReleasesAsync(CancellationToken cancellationToken)
        {
            Calls++;
            WhenAsked?.Invoke();
            return Failure is null ? Task.FromResult(Releases) : Task.FromException<IReadOnlyList<ReleaseInfo>>(Failure);
        }
    }
}
