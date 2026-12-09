using Microsoft.Extensions.Time.Testing;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Controllers;

public class ControllerScannerTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeTransport _transport = new();

    [Fact]
    public void Unpaired_right_click_v2_is_reported_with_address_model_side_and_rssi()
    {
        using var scanner = new ControllerScanner(_transport, _time);
        var seen = new List<DiscoveredController>();
        scanner.ControllerSeen += (_, c) => seen.Add(c);

        scanner.Start();
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A, rssi: -55));

        var controller = Assert.Single(seen);
        Assert.Equal(FakeTransport.RightClick, controller.Address);
        Assert.Equal("Click V2 right", controller.Identity.DisplayName);
        Assert.True(controller.Identity.IsSupported);
        Assert.Equal(-55, controller.Rssi);
        Assert.Equal("Zwift Click", controller.LocalName);
        Assert.Equal(_time.GetUtcNow(), controller.SeenAt);
    }

    [Fact]
    public void Local_name_from_a_scan_response_is_kept_for_later_advertisements()
    {
        using var scanner = new ControllerScanner(_transport, _time);
        var names = new List<string?>();
        scanner.ControllerSeen += (_, c) => names.Add(c.LocalName);

        scanner.Start();
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A, name: null));
        _transport.Advertise(new RawAdvertisement(FakeTransport.RightClick, -60, "Zwift Click", []));
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A, name: null));
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.LeftClick, 0x0B, name: null));

        Assert.Equal([null, "Zwift Click", null], names);
    }

    [Fact]
    public void Left_click_v2_is_reported_as_not_supported()
    {
        using var scanner = new ControllerScanner(_transport, _time);
        DiscoveredController? seen = null;
        scanner.ControllerSeen += (_, c) => seen = c;

        scanner.Start();
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.LeftClick, 0x0B));

        Assert.NotNull(seen);
        Assert.Equal("Click V2 left", seen.Identity.DisplayName);
        Assert.False(seen.Identity.IsSupported);
    }

    [Fact]
    public void Non_zwift_devices_are_ignored()
    {
        using var scanner = new ControllerScanner(_transport, _time);
        var seen = 0;
        var raw = 0;
        scanner.ControllerSeen += (_, _) => seen++;
        scanner.RawTraffic += (_, _) => raw++;

        scanner.Start();
        _transport.Advertise(new RawAdvertisement(0x1234, -40, "Phone", [new ManufacturerSection(0x004C, [0x0A])]));
        _transport.Advertise(new RawAdvertisement(0x5678, -40, null, []));

        Assert.Equal(0, seen);
        Assert.Equal(0, raw);
    }

    [Fact]
    public void Zwift_advertisement_gives_a_raw_record_with_company_id_first()
    {
        using var scanner = new ControllerScanner(_transport, _time);
        RawTrafficRecord? record = null;
        scanner.RawTraffic += (_, r) => record = r;

        scanner.Start();
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A));

        Assert.Equal(
            new RawTrafficRecord(_time.GetUtcNow(), RawDirection.Advertisement, "C1:00:00:00:00:01", [0x4A, 0x09, 0x0A, 0x11, 0x22]),
            record);
    }

    [Fact]
    public void Start_and_stop_control_scanning_once()
    {
        var scanner = new ControllerScanner(_transport, _time);
        var seen = 0;
        scanner.ControllerSeen += (_, _) => seen++;

        scanner.Start();
        scanner.Start();
        Assert.True(_transport.Scanning);

        scanner.Dispose();
        scanner.Stop();
        _transport.Advertise(FakeTransport.ZwiftAdvertisement(FakeTransport.RightClick, 0x0A));

        Assert.False(_transport.Scanning);
        Assert.Equal(0, seen);
        Assert.Equal(["scan start", "scan stop"], _transport.Log);
    }
}
