using OpenBikeClick.Core.Click;

namespace OpenBikeClick.Core.Tests.Click;

public class ClickUuidsTests
{
    [Fact]
    public void Zwift_uuids_use_the_zwift_base()
    {
        Assert.Equal(new Guid("00000002-19ca-4651-86e5-fa29dcdd09d1"), ClickUuids.Async);
        Assert.Equal(new Guid("00000003-19ca-4651-86e5-fa29dcdd09d1"), ClickUuids.SyncRx);
        Assert.Equal(new Guid("00000004-19ca-4651-86e5-fa29dcdd09d1"), ClickUuids.SyncTx);
    }

    [Fact]
    public void Standard_uuids_use_the_bluetooth_base()
    {
        Assert.Equal(new Guid("0000180f-0000-1000-8000-00805f9b34fb"), ClickUuids.BatteryService);
        Assert.Equal(new Guid("00002a19-0000-1000-8000-00805f9b34fb"), ClickUuids.BatteryLevel);
        Assert.Equal(new Guid("0000180a-0000-1000-8000-00805f9b34fb"), ClickUuids.DeviceInformationService);
        Assert.Equal(new Guid("00002a26-0000-1000-8000-00805f9b34fb"), ClickUuids.FirmwareRevision);
    }
}
