namespace OpenBikeClick.Core.Controllers;

/// <summary>Identifies Zwift controllers from the manufacturer data in their advertisements.</summary>
public static class ZwiftAdvertisementClassifier
{
    /// <summary>Bluetooth SIG company identifier of Zwift.</summary>
    public const ushort ZwiftCompanyId = 0x094A;

    /// <summary>Classifies one manufacturer data section.</summary>
    /// <param name="companyId">The section's company identifier.</param>
    /// <param name="data">The section's data, without the company identifier.</param>
    /// <returns>The controller identity, or <c>null</c> when the data is not from a Zwift device.</returns>
    public static ControllerIdentity? Classify(ushort companyId, ReadOnlySpan<byte> data)
    {
        if (companyId != ZwiftCompanyId || data.IsEmpty)
        {
            return null;
        }

        var deviceType = data[0];
        var (model, side) = deviceType switch
        {
            0x09 => (ControllerModel.ClickV1, ControllerSide.None),
            0x0A => (ControllerModel.ClickV2, ControllerSide.Right),
            0x0B => (ControllerModel.ClickV2, ControllerSide.Left),
            0x02 => (ControllerModel.Play, ControllerSide.Right),
            0x03 => (ControllerModel.Play, ControllerSide.Left),
            0x0E => (ControllerModel.Play, ControllerSide.None),
            0x07 => (ControllerModel.Ride, ControllerSide.Right),
            0x08 => (ControllerModel.Ride, ControllerSide.Left),
            _ => (ControllerModel.Unknown, ControllerSide.None),
        };

        return new ControllerIdentity(model, side, deviceType);
    }
}
