using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.Controllers;

public sealed class ScanSwitchTests
{
    private readonly FakeWatcher _watcher = new();
    private readonly ScanSwitch _scans;

    public ScanSwitchTests()
    {
        _scans = new ScanSwitch(_watcher);
    }

    [Fact]
    public void First_caller_starts_and_last_caller_stops_the_watcher()
    {
        _scans.Start();
        _scans.Start();
        _scans.Stop();
        Assert.Equal(["start"], _watcher.Calls);

        _scans.Stop();
        Assert.Equal(["start", "stop"], _watcher.Calls);
        Assert.False(_scans.Active);
    }

    [Fact]
    public void Start_while_the_watcher_is_stopping_waits_for_it_to_stop()
    {
        // Regression (9.3): each 30 s advertisement window stops and at once restarts the watcher. Windows stops it
        // asynchronously, and Start while it was still stopping did nothing, so every second window saw nothing.
        _scans.Start();
        _scans.Stop();
        Assert.Equal(WatcherState.Stopping, _watcher.State);

        _scans.Start();
        Assert.Equal(["start", "stop"], _watcher.Calls);

        _watcher.FinishStopping(failed: false);
        _scans.OnWatcherStopped(failed: false);
        Assert.Equal(["start", "stop", "start"], _watcher.Calls);
        Assert.Equal(WatcherState.Started, _watcher.State);
    }

    [Fact]
    public void Pending_start_is_dropped_when_the_last_caller_stops_first()
    {
        _scans.Start();
        _scans.Stop();
        _scans.Start();
        _scans.Stop();

        _watcher.FinishStopping(failed: false);
        _scans.OnWatcherStopped(failed: false);

        Assert.Equal(["start", "stop"], _watcher.Calls);
    }

    [Fact]
    public void Watcher_stopped_by_windows_while_needed_is_restarted_once()
    {
        _scans.Start();

        _watcher.FinishStopping(failed: true);
        _scans.OnWatcherStopped(failed: true);
        Assert.Equal(["start", "start"], _watcher.Calls);

        // It fails again at once, for example with the radio off: no loop; the next caller's start tries again.
        _watcher.FinishStopping(failed: true);
        _scans.OnWatcherStopped(failed: true);
        Assert.Equal(["start", "start"], _watcher.Calls);

        _scans.Stop();
        _scans.Start();
        Assert.Equal(["start", "start", "start"], _watcher.Calls);
    }

    [Fact]
    public void Stop_event_after_the_last_caller_stopped_starts_nothing()
    {
        _scans.Start();
        _scans.Stop();

        _watcher.FinishStopping(failed: false);
        _scans.OnWatcherStopped(failed: false);

        Assert.Equal(["start", "stop"], _watcher.Calls);
    }

    [Fact]
    public void Clear_stops_the_watcher_and_forgets_every_caller()
    {
        _scans.Start();
        _scans.Start();

        _scans.Clear();

        Assert.False(_scans.Active);
        Assert.Equal(["start", "stop"], _watcher.Calls);
    }

    private sealed class FakeWatcher : IScanWatcher
    {
        public List<string> Calls { get; } = [];

        public WatcherState State { get; private set; } = WatcherState.Stopped;

        public void Start()
        {
            Calls.Add("start");
            if (State != WatcherState.Stopping)
            {
                State = WatcherState.Started;
            }
        }

        public void Stop()
        {
            Calls.Add("stop");
            State = WatcherState.Stopping;
        }

        public void FinishStopping(bool failed) => State = failed ? WatcherState.Stopped : WatcherState.Stopped;
    }
}
