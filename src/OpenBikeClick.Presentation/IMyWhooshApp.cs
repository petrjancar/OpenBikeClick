namespace OpenBikeClick.Presentation;

/// <summary>MyWhoosh on this PC, as the "Open MyWhoosh" button needs to know it.</summary>
public enum MyWhooshState
{
    /// <summary>Not running, and the Microsoft Store version is not installed for the current user.</summary>
    NotInstalled,

    /// <summary>Installed and not running.</summary>
    NotRunning,

    /// <summary>Running, connected or not, wherever it was installed from.</summary>
    Running,
}

/// <summary>Finds, starts and follows the MyWhoosh app in Windows (open-mywhoosh design D4 to D6).</summary>
public interface IMyWhooshApp
{
    /// <summary>Raised on any thread when <see cref="State"/> has changed.</summary>
    event EventHandler? StateChanged;

    MyWhooshState State { get; }

    /// <summary>Starts MyWhoosh unless it already runs. Returns false when Windows cannot start it.</summary>
    Task<bool> OpenAsync();
}
