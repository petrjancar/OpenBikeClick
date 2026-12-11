using System.Collections.ObjectModel;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The window's log: the newest <see cref="Capacity"/> entries, newest first, without debug entries, so a long
/// ride does not use unbounded memory (winui-app design D7). Change it on the UI thread only.
/// </summary>
public sealed class ActivityList(int capacity = ActivityList.DefaultCapacity) : ObservableCollection<ActivityEntry>
{
    public const int DefaultCapacity = 500;

    public int Capacity { get; } = capacity > 0 ? capacity : throw new ArgumentOutOfRangeException(nameof(capacity));

    /// <summary>Feeds the list from a log, moving each entry to the UI thread.</summary>
    public void Attach(ActivityLog log, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(dispatcher);
        log.EntryAdded += (_, entry) =>
        {
            if (entry.ShownInWindow)
            {
                dispatcher.Post(() => AddNewest(entry));
            }
        };
    }

    /// <summary>Puts <paramref name="entry"/> first and drops the oldest past the capacity; debug entries are ignored.</summary>
    public void AddNewest(ActivityEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!entry.ShownInWindow)
        {
            return;
        }

        Insert(0, entry);
        while (Count > Capacity)
        {
            RemoveAt(Count - 1);
        }
    }
}
