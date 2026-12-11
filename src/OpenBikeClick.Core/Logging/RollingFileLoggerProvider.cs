using System.Globalization;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace OpenBikeClick.Core.Logging;

/// <summary>
/// Writes the log to one file a day, <c>openbikeclick-yyyyMMdd.log</c> by local date, and deletes files older
/// than 7 days at start and at each day change (winui-app design D7). Callers only queue a line: one
/// background writer does all file work, so the button path never waits on disk.
/// </summary>
public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    public const string FilePrefix = "openbikeclick-";
    public const string FileExtension = ".log";
    public const int RetentionDays = 7;

    private const string DateFormat = "yyyyMMdd";

    private readonly string _folder;
    private readonly TimeProvider _time;
    private readonly LogLevel _minimumLevel;
    private readonly Func<string, Stream> _openFile;
    private readonly Channel<Item> _queue = Channel.CreateUnbounded<Item>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Task _writer;
    private DateOnly? _day;
    private StreamWriter? _file;

    /// <param name="folder">The log folder; created when missing.</param>
    /// <param name="openFile">Opens a log file for appending; by default a shared-read <see cref="FileStream"/>.</param>
    public RollingFileLoggerProvider(string folder, TimeProvider time, LogLevel minimumLevel = LogLevel.Debug, Func<string, Stream>? openFile = null)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(time);
        _folder = folder;
        _time = time;
        _minimumLevel = minimumLevel;
        _openFile = openFile ?? (path => new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete));
        Directory.CreateDirectory(folder);
        DeleteOldFiles(Today(time.GetLocalNow()));
        _writer = Task.Run(WriteLoopAsync);
    }

    /// <summary>The file a line logged at <paramref name="localTime"/> goes to.</summary>
    public static string FileNameFor(DateTimeOffset localTime) =>
        FilePrefix + localTime.ToString(DateFormat, CultureInfo.InvariantCulture) + FileExtension;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <summary>Completes once every line queued so far is written and flushed.</summary>
    public Task FlushAsync()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_queue.Writer.TryWrite(new Item(default, null, done)))
        {
            done.TrySetResult();
        }

        return done.Task;
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        _writer.Wait(TimeSpan.FromSeconds(5));
    }

    private static DateOnly Today(DateTimeOffset localTime) => DateOnly.FromDateTime(localTime.DateTime);

    private static string LevelText(LogLevel level) => level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "CRT",
        _ => "---",
    };

    private void Enqueue(LogLevel level, string category, string message, Exception? exception)
    {
        var now = _time.GetLocalNow();
        var line = new StringBuilder()
            .Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture))
            .Append(' ').Append(LevelText(level))
            .Append(' ').Append(category)
            .Append(": ").Append(message);
        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        _queue.Writer.TryWrite(new Item(now, line.ToString(), null));
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            while (await _queue.Reader.WaitToReadAsync().ConfigureAwait(false))
            {
                while (_queue.Reader.TryRead(out var item))
                {
                    if (item.Line is { } line)
                    {
                        WriteLine(item.At, line);
                    }

                    if (item.Flushed is { } flushed)
                    {
                        _file?.Flush();
                        flushed.TrySetResult();
                    }
                }

                _file?.Flush();
            }
        }
        finally
        {
            _file?.Dispose();
            _file = null;
        }
    }

    private void WriteLine(DateTimeOffset at, string line)
    {
        try
        {
            var day = Today(at);
            if (_day != day || _file is null)
            {
                _file?.Dispose();
                _file = null;
                if (_day is not null && _day != day)
                {
                    DeleteOldFiles(day);
                }

                _day = day;
                _file = new StreamWriter(_openFile(Path.Combine(_folder, FileNameFor(at))), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }

            _file.WriteLine(line);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The log must never stop the app; the next line tries to open the file again.
            _file?.Dispose();
            _file = null;
        }
    }

    /// <summary>Deletes log files dated more than <see cref="RetentionDays"/> days before <paramref name="today"/>.</summary>
    private void DeleteOldFiles(DateOnly today)
    {
        var oldest = today.AddDays(-RetentionDays);
        foreach (var path in Directory.EnumerateFiles(_folder, FilePrefix + "*" + FileExtension))
        {
            var name = Path.GetFileNameWithoutExtension(path)[FilePrefix.Length..];
            if (DateOnly.TryParseExact(name, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date < oldest)
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Try again at the next day change.
                }
            }
        }
    }

    private sealed record Item(DateTimeOffset At, string? Line, TaskCompletionSource? Flushed);

    private sealed class FileLogger(RollingFileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= provider._minimumLevel;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (IsEnabled(logLevel))
            {
                provider.Enqueue(logLevel, category, formatter(state, exception), exception);
            }
        }
    }
}
