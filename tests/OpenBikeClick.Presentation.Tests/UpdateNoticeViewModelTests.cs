using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Presentation.Tests;

public sealed class UpdateNoticeViewModelTests
{
    private readonly RecordingActions _actions = new();

    private static AvailableUpdate Update(string version, bool prerelease = false) =>
        new(SemanticVersion.Parse(version), prerelease, new Uri($"https://github.com/petrjancar/OpenBikeClick/releases/tag/v{version}"));

    [Fact]
    public void Closed_until_an_update_is_shown()
    {
        var notice = new UpdateNoticeViewModel(_actions);

        Assert.False(notice.IsOpen);
        Assert.Equal("", notice.Message);
    }

    [Fact]
    public void Shows_a_release()
    {
        var notice = new UpdateNoticeViewModel(_actions);
        var changed = new List<string?>();
        notice.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        notice.Show(Update("0.5.0"));

        Assert.True(notice.IsOpen);
        Assert.Equal("OpenBikeClick 0.5.0 is available.", notice.Message);
        Assert.Equal([nameof(notice.Message), nameof(notice.IsOpen)], changed);
    }

    [Fact]
    public void Says_when_it_is_a_pre_release()
    {
        var notice = new UpdateNoticeViewModel(_actions);

        notice.Show(Update("0.5.0-beta.1", prerelease: true));

        Assert.Equal("OpenBikeClick 0.5.0-beta.1 is available. This is a pre-release.", notice.Message);
    }

    [Fact]
    public void View_release_opens_the_page_and_keeps_the_notice()
    {
        var notice = new UpdateNoticeViewModel(_actions);
        notice.Show(Update("0.5.0"));

        notice.ViewReleaseCommand.Execute(null);

        Assert.Equal(["web https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.5.0"], _actions.Calls);
        Assert.True(notice.IsOpen);
    }

    [Fact]
    public void View_release_does_nothing_before_an_update()
    {
        var notice = new UpdateNoticeViewModel(_actions);

        Assert.False(notice.ViewReleaseCommand.CanExecute(null));
        notice.ViewReleaseCommand.Execute(null);

        Assert.Empty(_actions.Calls);
    }

    [Fact]
    public void Closed_notice_stays_closed_for_this_run()
    {
        var notice = new UpdateNoticeViewModel(_actions);
        notice.Show(Update("0.5.0"));

        notice.IsOpen = false;
        notice.Show(Update("0.6.0"));

        Assert.False(notice.IsOpen);
        Assert.Equal("OpenBikeClick 0.5.0 is available.", notice.Message);
    }

    [Fact]
    public void Shown_once_per_run()
    {
        var notice = new UpdateNoticeViewModel(_actions);
        notice.Show(Update("0.5.0"));
        var changed = new List<string?>();
        notice.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        notice.Show(Update("0.6.0"));

        Assert.Equal("OpenBikeClick 0.5.0 is available.", notice.Message);
        Assert.Empty(changed);
    }
}
