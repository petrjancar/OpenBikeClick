using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Settings;

namespace OpenBikeClick.Presentation;

/// <summary>The settings in use, shared by the pages; every change is saved at once (FR-25).</summary>
public sealed class SettingsService(ISettingsStore store, AppSettings initial, ActivityLog log, TimeProvider time)
{
    private readonly Lock _gate = new();
    private AppSettings _current = initial ?? throw new ArgumentNullException(nameof(initial));

    /// <summary>Raised after every <see cref="Update"/>, on the thread that called it.</summary>
    public event EventHandler? Changed;

    public AppSettings Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <summary>Applies <paramref name="change"/> and saves the result; a failed save is logged and the change kept for this run.</summary>
    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        AppSettings next;
        lock (_gate)
        {
            next = change(_current);
            _current = next;
        }

        try
        {
            store.Save(next);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            log.Add(new ActivityEntry(time.GetUtcNow(), ActivityKind.Warning, "Settings could not be saved", exception.Message));
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
