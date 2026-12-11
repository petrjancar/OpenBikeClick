namespace OpenBikeClick.Core.Controllers;

/// <summary>Where the advertisement watcher is; Windows stops it asynchronously.</summary>
public enum WatcherState
{
    Stopped,
    Started,
    Stopping,
}

/// <summary>The advertisement watcher as <see cref="ScanSwitch"/> drives it.</summary>
public interface IScanWatcher
{
    WatcherState State { get; }

    void Start();

    void Stop();
}

/// <summary>
/// Starts and stops one advertisement watcher for any number of callers (winui-app design D3). A start while
/// Windows is still stopping the watcher waits for the stop to finish, and a watcher that Windows stops by itself
/// while it is needed is restarted once (both found on hardware, task 9.3).
/// </summary>
public sealed class ScanSwitch(IScanWatcher watcher)
{
    private readonly Lock _gate = new();
    private readonly ScanCounter _scans = new();
    private bool _startWhenStopped;
    private bool _restartedAfterAbort;

    public bool Active => _scans.Active;

    public void Start()
    {
        lock (_gate)
        {
            if (_scans.Acquire())
            {
                _restartedAfterAbort = false;
                StartWatcher();
            }
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_scans.Release())
            {
                StopWatcher();
            }
        }
    }

    /// <summary>Forgets every caller and stops the watcher.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _scans.Clear();
            StopWatcher();
        }
    }

    /// <summary>Call from the watcher's Stopped event; <paramref name="failed"/> when Windows stopped it with an error.</summary>
    public void OnWatcherStopped(bool failed)
    {
        lock (_gate)
        {
            if (!_scans.Active)
            {
                _startWhenStopped = false;
                return;
            }

            if (_startWhenStopped)
            {
                _startWhenStopped = false;
                watcher.Start();
            }
            else if (failed && !_restartedAfterAbort)
            {
                _restartedAfterAbort = true;
                watcher.Start();
            }
        }
    }

    private void StartWatcher()
    {
        switch (watcher.State)
        {
            case WatcherState.Started:
                break;
            case WatcherState.Stopping:
                _startWhenStopped = true;
                break;
            default:
                watcher.Start();
                break;
        }
    }

    private void StopWatcher()
    {
        _startWhenStopped = false;
        if (watcher.State == WatcherState.Started)
        {
            watcher.Stop();
        }
    }
}
