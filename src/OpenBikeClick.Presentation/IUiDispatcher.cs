namespace OpenBikeClick.Presentation;

/// <summary>Runs work on the UI thread; view models never touch UI state from BLE or TCP threads (design D7).</summary>
public interface IUiDispatcher
{
    /// <summary>Queues <paramref name="action"/> to run on the UI thread.</summary>
    void Post(Action action);
}
