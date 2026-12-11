using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Core.Tests.Logging;

public sealed class RollingFileLoggerProviderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "obc-logs-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 23, 59, 0, TimeSpan.Zero));

    public RollingFileLoggerProviderTests()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public async Task Lines_go_to_the_file_of_the_day_with_time_level_and_category()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time);
        var logger = provider.CreateLogger("OpenBikeClick");

        logger.LogInformation("Advertising started | OpenBikeClick on port 47811 | ");
        await provider.FlushAsync();

        var line = Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log")));
        Assert.Equal("2026-12-11 23:59:00.000 +00:00 INF OpenBikeClick: Advertising started | OpenBikeClick on port 47811 | ", line);
    }

    [Fact]
    public async Task Entries_after_midnight_go_to_a_new_file()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time);
        var logger = provider.CreateLogger("x");

        logger.LogInformation("before");
        _time.Advance(TimeSpan.FromMinutes(2));
        logger.LogInformation("after");
        await provider.FlushAsync();

        Assert.EndsWith("before", Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log"))), StringComparison.Ordinal);
        Assert.EndsWith("after", Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261212.log"))), StringComparison.Ordinal);
    }

    [Fact]
    public void Start_deletes_files_older_than_seven_days_and_keeps_newer_ones()
    {
        Directory.CreateDirectory(_folder);
        var eightDays = Touch("openbikeclick-20261203.log");
        var sevenDays = Touch("openbikeclick-20261204.log");
        var threeDays = Touch("openbikeclick-20261208.log");
        var other = Touch("notes.log");
        var badDate = Touch("openbikeclick-2026xx08.log");

        using var provider = new RollingFileLoggerProvider(_folder, _time);

        Assert.False(File.Exists(eightDays));
        Assert.True(File.Exists(sevenDays));
        Assert.True(File.Exists(threeDays));
        Assert.True(File.Exists(other));
        Assert.True(File.Exists(badDate));
    }

    [Fact]
    public async Task Day_change_deletes_files_that_became_too_old()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time);
        var logger = provider.CreateLogger("x");
        logger.LogInformation("today");
        await provider.FlushAsync();
        var sevenDays = Touch("openbikeclick-20261204.log");

        _time.Advance(TimeSpan.FromMinutes(2));
        logger.LogInformation("tomorrow");
        await provider.FlushAsync();

        Assert.False(File.Exists(sevenDays));
        Assert.True(File.Exists(Path.Combine(_folder, "openbikeclick-20261211.log")));
    }

    [Fact]
    public async Task Debug_entries_are_written_and_none_is_skipped()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time);
        var logger = provider.CreateLogger("x");

        logger.LogDebug("OBC out | 01 02 01 | ");
        logger.Log(LogLevel.None, "never");
        await provider.FlushAsync();

        Assert.Contains("DBG x: OBC out", Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log"))), StringComparison.Ordinal);
        Assert.False(logger.IsEnabled(LogLevel.None));
    }

    [Fact]
    public async Task Minimum_level_filters_lower_entries()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time, LogLevel.Information);
        var logger = provider.CreateLogger("x");

        logger.LogDebug("hidden");
        logger.LogWarning("shown");
        await provider.FlushAsync();

        Assert.Contains("WRN x: shown", Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log"))), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Exceptions_are_written_after_the_message()
    {
        using var provider = new RollingFileLoggerProvider(_folder, _time);

        provider.CreateLogger("x").LogError(new InvalidOperationException("boom"), "failed");
        await provider.FlushAsync();

        var text = ReadText(Path.Combine(_folder, "openbikeclick-20261211.log"));
        Assert.Contains("ERR x: failed", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException: boom", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logging_does_not_wait_for_a_slow_disk()
    {
        using var gate = new ManualResetEventSlim(false);
        var stream = new GatedStream(gate);
        using var provider = new RollingFileLoggerProvider(_folder, _time, openFile: _ => stream);
        var logger = provider.CreateLogger("x");

        var started = DateTime.UtcNow;
        for (var i = 0; i < 1000; i++)
        {
            logger.LogInformation("press {Index}", i);
        }

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(1));
        gate.Set();
        await provider.FlushAsync();
        Assert.Equal(1000, stream.Text().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public async Task A_file_that_cannot_be_opened_does_not_stop_logging()
    {
        var attempts = 0;
        using var provider = new RollingFileLoggerProvider(_folder, _time, openFile: path =>
        {
            if (++attempts == 1)
            {
                throw new IOException("locked");
            }

            return new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        });
        var logger = provider.CreateLogger("x");

        logger.LogInformation("lost");
        logger.LogInformation("kept");
        await provider.FlushAsync();

        Assert.EndsWith("kept", Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log"))), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Flush_after_dispose_completes()
    {
        var provider = new RollingFileLoggerProvider(_folder, _time);
        provider.CreateLogger("x").LogInformation("last");

        provider.Dispose();
        await provider.FlushAsync();

        Assert.Single(ReadLines(Path.Combine(_folder, "openbikeclick-20261211.log")));
    }

    [Fact]
    public void File_name_uses_the_local_date()
    {
        Assert.Equal("openbikeclick-20261211.log", RollingFileLoggerProvider.FileNameFor(new DateTimeOffset(2026, 12, 11, 0, 30, 0, TimeSpan.FromHours(1))));
    }

    /// <summary>Reads a log file the writer still holds open, as a text editor would.</summary>
    private static string ReadText(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string[] ReadLines(string path) => ReadText(path).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private string Touch(string name)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, "x");
        return path;
    }

    /// <summary>A stream whose writes wait until the gate opens, standing in for a slow disk.</summary>
    private sealed class GatedStream(ManualResetEventSlim gate) : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count)
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            base.Write(buffer);
        }

        public override void Close()
        {
            // Keep the text readable after the writer is disposed.
        }

        public string Text() => System.Text.Encoding.UTF8.GetString(ToArray());
    }
}
