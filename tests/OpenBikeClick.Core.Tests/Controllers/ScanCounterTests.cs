using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Controllers;

public sealed class ScanCounterTests
{
    [Fact]
    public void First_acquire_starts_and_last_release_stops()
    {
        var counter = new ScanCounter();

        Assert.True(counter.Acquire());
        Assert.False(counter.Acquire());
        Assert.False(counter.Release());
        Assert.True(counter.Active);
        Assert.True(counter.Release());
        Assert.False(counter.Active);
    }

    [Fact]
    public void Release_without_acquire_never_goes_below_zero()
    {
        var counter = new ScanCounter();

        Assert.False(counter.Release());
        Assert.False(counter.Release());
        Assert.True(counter.Acquire());
        Assert.True(counter.Active);
    }

    [Fact]
    public void Clear_drops_every_caller()
    {
        var counter = new ScanCounter();
        counter.Acquire();
        counter.Acquire();

        counter.Clear();

        Assert.False(counter.Active);
        Assert.True(counter.Acquire());
    }

    [Fact]
    public async Task Scanner_stopping_leaves_a_waiting_session_scanning()
    {
        var time = new FakeTimeProvider();
        var transport = new FakeTransport();
        transport.AddConnection(FakeTransport.RightClick);
        await using var session = new ControllerSession(transport, time);
        using var scanner = new ControllerScanner(transport, time);

        scanner.Start();
        var connecting = session.ConnectAsync(FakeTransport.RightClick, TestContext.Current.CancellationToken);
        scanner.Stop();

        Assert.True(transport.Scanning);
        transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A));
        var result = await connecting;

        Assert.Equal(ConnectOutcome.Ready, result.Outcome);
        Assert.False(transport.Scanning);
    }

    [Fact]
    public void Scanner_stopped_twice_releases_its_scan_once()
    {
        var transport = new FakeTransport();
        using var scanner = new ControllerScanner(transport, TimeProvider.System);
        transport.StartScanning();

        scanner.Start();
        scanner.Stop();
        scanner.Stop();

        Assert.True(transport.Scanning);
    }
}
