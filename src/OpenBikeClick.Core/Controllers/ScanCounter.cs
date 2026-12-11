namespace OpenBikeClick.Core.Controllers;

/// <summary>
/// Counts the callers that need advertisement scanning, so one caller's stop never ends a scan another
/// still needs: the device list and a waiting reconnect share one watcher (winui-app design D3).
/// </summary>
public sealed class ScanCounter
{
    private readonly Lock _gate = new();
    private int _count;

    /// <summary>Whether at least one caller holds a scan.</summary>
    public bool Active
    {
        get
        {
            lock (_gate)
            {
                return _count > 0;
            }
        }
    }

    /// <summary>Adds a caller; returns <c>true</c> when it is the first, so scanning must start.</summary>
    public bool Acquire()
    {
        lock (_gate)
        {
            return ++_count == 1;
        }
    }

    /// <summary>Removes a caller; returns <c>true</c> when it was the last, so scanning must stop. Never goes below zero.</summary>
    public bool Release()
    {
        lock (_gate)
        {
            if (_count == 0)
            {
                return false;
            }

            return --_count == 0;
        }
    }

    /// <summary>Drops every caller, for disposal.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _count = 0;
        }
    }
}
