using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpenBikeClick.Presentation;
using Windows.ApplicationModel.Core;
using Windows.Management.Deployment;
using Windows.Win32;
using Windows.Win32.UI.Accessibility;

namespace OpenBikeClick.App;

/// <summary>
/// The Microsoft Store version of MyWhoosh in Windows (open-mywhoosh design D4, D5). Nothing polls: the app looks
/// for MyWhoosh when another window comes to the front, which a starting MyWhoosh does and so does the rider's
/// return to this window, and when a MyWhoosh process ends. Create it on the window's thread, which receives the
/// foreground events; the looking itself runs on the thread pool.
/// </summary>
internal sealed partial class MyWhooshApp : IMyWhooshApp, IDisposable
{
    private const string PackageFamily = "MyWhooshTechnologyService.644173E064ED2_eps1123pz0kt0";

    /// <summary>The game's entry; the package also lists a setup program for its prerequisites.</summary>
    private const string AppId = PackageFamily + "!MYWHOOSH";

    /// <summary>The launcher and the game both have this name.</summary>
    private const string ProcessName = "MyWhoosh";

    private static readonly TimeSpan StartStep = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(5);

    private readonly ILogger _logger;
    private readonly Lock _gate = new();
    private readonly WINEVENTPROC _onForeground;
    private readonly UnhookWinEventSafeHandle _hook;
    private List<Process> _running = [];
    private volatile MyWhooshState _state;
    private volatile bool _waitingForEnd;
    private bool _disposed;

    public MyWhooshApp(ILogger logger)
    {
        _logger = logger;
        lock (_gate)
        {
            _state = Look();
        }

        // Kept in a field: Windows calls the delegate for as long as the hook lives.
        _onForeground = (_, _, _, _, _, _, _) =>
        {
            if (!_waitingForEnd)
            {
                Task.Run(Update);
            }
        };
        _hook = PInvoke.SetWinEventHook(PInvoke.EVENT_SYSTEM_FOREGROUND, PInvoke.EVENT_SYSTEM_FOREGROUND, null, _onForeground, 0, 0, PInvoke.WINEVENT_OUTOFCONTEXT);
        if (_hook.IsInvalid)
        {
            LogNoForegroundEvents(_logger);
        }
    }

    public event EventHandler? StateChanged;

    public MyWhooshState State => _state;

    public async Task<bool> OpenAsync()
    {
        try
        {
            // The state may be behind; never start a second MyWhoosh.
            await Task.Run(Update).ConfigureAwait(false);
            if (_state == MyWhooshState.Running)
            {
                return true;
            }

            if (FindEntry() is not { } entry)
            {
                LogNotFound(_logger, AppId);
                return false;
            }

            if (!await entry.LaunchAsync().AsTask().ConfigureAwait(false))
            {
                LogRefused(_logger, AppId);
                return false;
            }

            // The button stays disabled until the process is there, so that a second click cannot come in between.
            for (var waited = TimeSpan.Zero; _state != MyWhooshState.Running && waited < StartTimeout; waited += StartStep)
            {
                await Task.Delay(StartStep).ConfigureAwait(false);
                Update();
            }

            return true;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            LogFailed(_logger, exception, AppId);
            return false;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            Release(_running);
            _running = [];
        }

        // Only the window's thread can remove the hook; from another one this does nothing, and Windows
        // removes the hook when the app ends, which is when this is called.
        _hook.Dispose();
    }

    private static AppListEntry? FindEntry() =>
        new PackageManager().FindPackagesForUser("", PackageFamily)
            .SelectMany(package => package.GetAppListEntries())
            .FirstOrDefault(entry => entry.AppUserModelId == AppId);

    private static void Release(List<Process> processes)
    {
        foreach (var process in processes)
        {
            process.Dispose();
        }
    }

    private void Update()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            var state = Look();
            if (state == _state)
            {
                return;
            }

            _state = state;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Finds the MyWhoosh processes and asks Windows to report their end. Call it with the lock held.</summary>
    private MyWhooshState Look()
    {
        var running = new List<Process>();
        var waiting = true;
        foreach (var process in Process.GetProcessesByName(ProcessName))
        {
            try
            {
                // On another thread: HasExited below can raise the event while this one holds the lock.
                process.Exited += (_, _) => Task.Run(Update);
                process.EnableRaisingEvents = true;
                if (process.HasExited)
                {
                    process.Dispose();
                    continue;
                }
            }
            catch (InvalidOperationException)
            {
                // It ended while we were looking.
                process.Dispose();
                continue;
            }
            catch (Win32Exception)
            {
                // Windows does not let us wait for it, so keep looking at the foreground events.
                waiting = false;
            }

            running.Add(process);
        }

        Release(_running);
        _running = running;
        _waitingForEnd = waiting && running.Count > 0;
        if (running.Count > 0)
        {
            return MyWhooshState.Running;
        }

        try
        {
            return FindEntry() is null ? MyWhooshState.NotInstalled : MyWhooshState.NotRunning;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Leave the button enabled: a click then shows the message and logs the reason.
            LogFailed(_logger, exception, AppId);
            return MyWhooshState.NotRunning;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open MyWhoosh: {AppId} is not installed for this user")]
    private static partial void LogNotFound(ILogger logger, string appId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open MyWhoosh: Windows did not start {AppId}")]
    private static partial void LogRefused(ILogger logger, string appId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not find or open MyWhoosh ({AppId})")]
    private static partial void LogFailed(ILogger logger, Exception exception, string appId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Windows reports no foreground changes; the Open MyWhoosh button may be behind")]
    private static partial void LogNoForegroundEvents(ILogger logger);
}
