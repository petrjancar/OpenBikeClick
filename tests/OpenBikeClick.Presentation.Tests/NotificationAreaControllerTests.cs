using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Settings;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

public sealed class NotificationAreaControllerTests
{
    private readonly FakeSettingsStore _store = new();
    private readonly RecordingActions _actions = new();
    private readonly FakeNotificationAreaIcon _icon = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Icon_is_shown_at_start_only_when_the_app_keeps_running(bool keepRunning)
    {
        using var area = Create(keepRunning, out _);

        area.Start();

        Assert.Equal(keepRunning, _icon.IsShown);
    }

    [Fact]
    public void Switching_the_setting_shows_and_removes_the_icon_at_once()
    {
        using var area = Create(keepRunning: false, out var settings);
        area.Start();

        settings.Update(s => s with { KeepRunningWhenClosed = true });
        Assert.True(_icon.IsShown);

        settings.Update(s => s with { KeepRunningWhenClosed = false });
        Assert.False(_icon.IsShown);
    }

    [Fact]
    public void Another_setting_leaves_the_icon_alone()
    {
        using var area = Create(keepRunning: true, out var settings);
        area.Start();

        settings.Update(s => s with { RawDump = true });

        Assert.True(_icon.IsShown);
        Assert.Equal(1, _icon.ShowCalls);
    }

    [Fact]
    public void Setting_changed_on_another_thread_reaches_the_icon_through_the_dispatcher()
    {
        var dispatcher = new QueuedDispatcher();
        using var area = Create(keepRunning: false, out var settings, dispatcher);
        area.Start();

        settings.Update(s => s with { KeepRunningWhenClosed = true });
        Assert.False(_icon.IsShown);

        dispatcher.RunAll();
        Assert.True(_icon.IsShown);
    }

    [Fact]
    public void Setting_changed_twice_before_the_dispatcher_runs_ends_in_the_last_state()
    {
        var dispatcher = new QueuedDispatcher();
        using var area = Create(keepRunning: false, out var settings, dispatcher);
        area.Start();

        settings.Update(s => s with { KeepRunningWhenClosed = true });
        settings.Update(s => s with { KeepRunningWhenClosed = false });
        dispatcher.RunAll();

        Assert.False(_icon.IsShown);
    }

    [Fact]
    public void Closing_the_window_hides_it_while_the_icon_is_shown()
    {
        using var area = Create(keepRunning: true, out _);
        area.Start();

        Assert.True(area.ShouldHideOnClose());
    }

    [Fact]
    public void Closing_the_window_quits_while_the_setting_is_off()
    {
        using var area = Create(keepRunning: false, out _);
        area.Start();

        Assert.False(area.ShouldHideOnClose());
        Assert.False(_icon.IsShown);
    }

    [Fact]
    public void Closing_the_window_quits_when_windows_refuses_the_icon()
    {
        _icon.Refused = true;
        using var area = Create(keepRunning: true, out _);
        area.Start();

        Assert.False(area.ShouldHideOnClose());
    }

    [Fact]
    public void Closing_the_window_tries_a_refused_icon_once_more()
    {
        _icon.Refused = true;
        using var area = Create(keepRunning: true, out _);
        area.Start();
        _icon.Refused = false;

        Assert.True(area.ShouldHideOnClose());
        Assert.True(_icon.IsShown);
    }

    [Fact]
    public void Closing_the_window_quits_when_the_icon_was_lost()
    {
        // Explorer stopped and did not come back: the icon was there at the start, and is not now.
        using var area = Create(keepRunning: true, out _);
        area.Start();
        _icon.Refused = true;

        Assert.False(area.ShouldHideOnClose());
    }

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, false)]
    public void App_starts_hidden_only_when_windows_starts_it_and_the_icon_is_there(bool startedByWindows, bool keepRunning, bool refused, bool hidden)
    {
        _icon.Refused = refused;
        using var area = Create(keepRunning, out _);
        area.Start();

        Assert.Equal(hidden, area.ShouldStartHidden(startedByWindows));
    }

    [Fact]
    public void Open_shows_the_window_and_quit_quits()
    {
        using var area = Create(keepRunning: true, out _);
        area.Start();

        _icon.ChooseOpen();
        _icon.ChooseQuit();

        Assert.Equal(["show window", "quit"], _actions.Calls);
    }

    [Fact]
    public void Quit_waits_until_the_menu_has_closed()
    {
        // The icon reports a choice from inside its window procedure; quitting destroys that window.
        var dispatcher = new QueuedDispatcher();
        using var area = Create(keepRunning: true, out _, dispatcher);
        area.Start();

        _icon.ChooseQuit();
        Assert.Empty(_actions.Calls);

        dispatcher.RunAll();
        Assert.Equal(["quit"], _actions.Calls);
    }

    [Fact]
    public void Disposing_removes_the_icon_and_stops_listening()
    {
        var area = Create(keepRunning: true, out var settings);
        area.Start();

        area.Dispose();
        area.Dispose();
        settings.Update(s => s with { KeepRunningWhenClosed = false });
        settings.Update(s => s with { KeepRunningWhenClosed = true });
        _icon.ChooseOpen();

        Assert.False(_icon.IsShown);
        Assert.Empty(_actions.Calls);
    }

    [Fact]
    public void Change_still_queued_when_the_app_quits_does_not_bring_the_icon_back()
    {
        var dispatcher = new QueuedDispatcher();
        var area = Create(keepRunning: false, out var settings, dispatcher);
        area.Start();
        settings.Update(s => s with { KeepRunningWhenClosed = true });

        area.Dispose();
        dispatcher.RunAll();

        Assert.False(_icon.IsShown);
    }

    [Fact]
    public void Settings_report_every_update_after_it_applies()
    {
        using var area = Create(keepRunning: false, out var settings);
        var seen = new List<bool>();
        settings.Changed += (_, _) => seen.Add(settings.Current.RawDump);

        settings.Update(s => s with { RawDump = true });
        _store.SaveFailure = new IOException("disk full");
        settings.Update(s => s with { RawDump = false });

        Assert.Equal([true, false], seen);
    }

    private NotificationAreaController Create(bool keepRunning, out SettingsService settings, IUiDispatcher? dispatcher = null)
    {
        settings = new SettingsService(
            _store, AppSettings.Default with { KeepRunningWhenClosed = keepRunning }, new ActivityLog(new RecordingLogger()), new FakeTimeProvider());
        return new NotificationAreaController(_icon, settings, _actions, dispatcher ?? new InlineDispatcher());
    }
}
