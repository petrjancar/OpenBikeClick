namespace OpenBikeClick.Core.Runtime;

/// <summary>Windows going to sleep and waking up; implemented by a thin OS adapter in the app (winui-app design D5).</summary>
public interface IPowerEvents
{
    /// <summary>Raised when Windows is about to sleep or hibernate.</summary>
    event EventHandler? Suspending;

    /// <summary>Raised when Windows has resumed. It may be raised more than once for one resume.</summary>
    event EventHandler? Resumed;
}
