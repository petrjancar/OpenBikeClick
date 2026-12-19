using System.Security;
using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

public sealed class StartupSwitchTests
{
    private const string Exe = @"C:\Users\rider\AppData\Local\Programs\OpenBikeClick\OpenBikeClick.exe";
    private const string Command = "\"" + Exe + "\" --startup";

    private readonly FakeStartupEntry _entry = new();
    private readonly List<ActivityEntry> _entries = [];

    [Fact]
    public void No_entry_is_off()
    {
        Assert.False(Create().IsOn);
    }

    [Theory]
    [InlineData(Command)]
    [InlineData("\"" + Exe + "\"")]
    [InlineData(Exe)]
    [InlineData(Exe + " --startup")]
    [InlineData(@"""c:\users\RIDER\appdata\local\programs\openbikeclick\openbikeclick.EXE"" --startup")]
    public void Entry_that_starts_this_app_is_on(string command)
    {
        _entry.Command = command;

        Assert.True(Create().IsOn);
    }

    [Theory]
    [InlineData(@"""C:\source\OpenBikeClick\bin\OpenBikeClick.exe"" --startup")]
    [InlineData("\"" + Exe + ".old\" --startup")]
    [InlineData(Exe + ".old")]
    [InlineData("\"" + Exe)]
    [InlineData("\"")]
    [InlineData("")]
    public void Entry_that_starts_something_else_is_off(string command)
    {
        _entry.Command = command;

        Assert.False(Create().IsOn);
    }

    [Theory]
    [InlineData(new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, true)]
    [InlineData(new byte[] { }, true)]
    [InlineData(new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 }, false)]
    [InlineData(new byte[] { 7, 0, 0, 0 }, false)]
    public void Entry_turned_off_in_windows_is_off(byte[] approval, bool on)
    {
        _entry.Command = Command;
        _entry.Approval = approval;

        Assert.Equal(on, Create().IsOn);
    }

    [Fact]
    public void Turning_on_writes_the_quoted_path_and_the_option()
    {
        var startup = Create();

        startup.Set(true);

        Assert.Equal(Command, _entry.Command);
        Assert.True(startup.IsOn);
        Assert.Empty(_entries);
    }

    [Fact]
    public void Turning_on_allows_a_start_turned_off_in_windows()
    {
        _entry.Command = Command;
        _entry.Approval = [3, 0, 0, 0];
        var startup = Create();

        startup.Set(true);

        Assert.Null(_entry.Approval);
        Assert.True(startup.IsOn);
    }

    [Fact]
    public void Turning_on_replaces_the_entry_of_another_copy()
    {
        _entry.Command = @"""C:\source\OpenBikeClick.exe"" --startup";

        Create().Set(true);

        Assert.Equal(Command, _entry.Command);
    }

    [Fact]
    public void Turning_off_removes_everything()
    {
        _entry.Command = Command;
        _entry.Approval = [2, 0, 0, 0];
        var startup = Create();

        startup.Set(false);

        Assert.Null(_entry.Command);
        Assert.Null(_entry.Approval);
        Assert.False(startup.IsOn);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void Refused_change_is_logged_and_the_old_state_stays(Exception refusal)
    {
        _entry.Refusal = refusal;
        var startup = Create();

        startup.Set(true);

        Assert.False(startup.IsOn);
        var entry = Assert.Single(_entries);
        Assert.Equal(ActivityKind.Warning, entry.Kind);
        Assert.Equal("Start with Windows could not be changed", entry.Event);
        Assert.Equal(refusal.Message, entry.Details);
    }

    [Fact]
    public void Entry_that_cannot_be_read_is_off()
    {
        _entry.Command = Command;
        _entry.ReadFailure = new UnauthorizedAccessException("denied");

        Assert.False(Create().IsOn);
    }

    [Theory]
    [InlineData(true, "--startup")]
    [InlineData(true, "--pretend-version", "0.1.0", "--startup")]
    [InlineData(false)]
    [InlineData(false, "--pretend-version", "0.1.0")]
    public void Option_tells_that_windows_started_the_app(bool expected, params string[] args)
    {
        Assert.Equal(expected, StartupSwitch.IsStartedByWindows(args));
    }

    public static TheoryData<Exception> Refusals() =>
        [new UnauthorizedAccessException("denied"), new IOException("marked for deletion"), new SecurityException("not allowed")];

    private StartupSwitch Create()
    {
        var log = new ActivityLog(new RecordingLogger());
        log.EntryAdded += (_, e) => _entries.Add(e);
        return new StartupSwitch(_entry, Exe, log, new FakeTimeProvider());
    }
}
