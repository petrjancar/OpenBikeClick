using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation.Tests;

public sealed class ActivityListTests
{
    private static ActivityEntry Entry(int i, ActivityKind kind = ActivityKind.Info) => new(DateTimeOffset.UnixEpoch.AddSeconds(i), kind, $"event {i}", "");

    [Fact]
    public void Keeps_only_the_newest_entries_newest_first()
    {
        var list = new ActivityList();

        for (var i = 0; i < 5000; i++)
        {
            list.AddNewest(Entry(i));
        }

        Assert.Equal(500, list.Count);
        Assert.Equal("event 4999", list[0].Event);
        Assert.Equal("event 4500", list[^1].Event);
    }

    [Fact]
    public void Debug_entries_are_not_shown()
    {
        var list = new ActivityList(3);

        list.AddNewest(Entry(1, ActivityKind.Debug));

        Assert.Empty(list);
        Assert.Equal(3, list.Capacity);
    }

    [Fact]
    public void Capacity_must_be_positive() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ActivityList(0));
}
