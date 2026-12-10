using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Tests.Controllers;

public class ZwiftAdvertisementClassifierTests
{
    private const ushort Zwift = ZwiftAdvertisementClassifier.ZwiftCompanyId;

    [Theory]
    [InlineData(0x0A, ControllerModel.ClickV2, ControllerSide.Right, "Click V2 right")]
    [InlineData(0x0B, ControllerModel.ClickV2, ControllerSide.Left, "Click V2 left")]
    [InlineData(0x09, ControllerModel.ClickV1, ControllerSide.None, "Click V1")]
    [InlineData(0x02, ControllerModel.Play, ControllerSide.Right, "Zwift Play right")]
    [InlineData(0x03, ControllerModel.Play, ControllerSide.Left, "Zwift Play left")]
    [InlineData(0x0E, ControllerModel.Play, ControllerSide.None, "Zwift Play")]
    [InlineData(0x07, ControllerModel.Ride, ControllerSide.Right, "Zwift Ride right")]
    [InlineData(0x08, ControllerModel.Ride, ControllerSide.Left, "Zwift Ride left")]
    [InlineData(0x42, ControllerModel.Unknown, ControllerSide.None, "Zwift device 0x42")]
    public void Device_type_byte_gives_model_and_side(byte deviceType, ControllerModel model, ControllerSide side, string name)
    {
        var identity = ZwiftAdvertisementClassifier.Classify(Zwift, [deviceType, 0x12, 0x34]);

        Assert.NotNull(identity);
        Assert.Equal(model, identity.Model);
        Assert.Equal(side, identity.Side);
        Assert.Equal(deviceType, identity.DeviceType);
        Assert.Equal(name, identity.DisplayName);
    }

    [Theory]
    [InlineData(0x0A, true)]
    [InlineData(0x0B, false)]
    [InlineData(0x09, false)]
    [InlineData(0x02, false)]
    [InlineData(0x03, false)]
    [InlineData(0x0E, false)]
    [InlineData(0x07, false)]
    [InlineData(0x08, false)]
    [InlineData(0x42, false)]
    public void Only_the_right_hand_click_v2_is_supported(byte deviceType, bool supported)
    {
        Assert.Equal(supported, ZwiftAdvertisementClassifier.Classify(Zwift, [deviceType])!.IsSupported);
    }

    [Fact]
    public void Other_companies_are_ignored()
    {
        Assert.Null(ZwiftAdvertisementClassifier.Classify(0x004C, [0x0A]));
    }

    [Fact]
    public void Empty_manufacturer_data_is_ignored()
    {
        Assert.Null(ZwiftAdvertisementClassifier.Classify(Zwift, []));
    }
}
