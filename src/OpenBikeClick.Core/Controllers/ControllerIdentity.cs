namespace OpenBikeClick.Core.Controllers;

public enum ControllerModel
{
    Unknown,
    ClickV1,
    ClickV2,
    Play,
    Ride,
}

public enum ControllerSide
{
    None,
    Left,
    Right,
}

/// <summary>What a Zwift controller's advertisement says about it.</summary>
/// <param name="DeviceType">The raw device type byte from the manufacturer data.</param>
public sealed record ControllerIdentity(ControllerModel Model, ControllerSide Side, byte DeviceType)
{
    /// <summary>Only the right-hand Click V2 is supported (FR-7).</summary>
    public bool IsSupported => Model == ControllerModel.ClickV2 && Side == ControllerSide.Right;

    public string DisplayName => Model switch
    {
        ControllerModel.ClickV1 => "Click V1",
        ControllerModel.ClickV2 => $"Click V2 {Side.ToString().ToLowerInvariant()}",
        ControllerModel.Play => Side == ControllerSide.None ? "Zwift Play" : $"Zwift Play {Side.ToString().ToLowerInvariant()}",
        ControllerModel.Ride => $"Zwift Ride {Side.ToString().ToLowerInvariant()}",
        _ => $"Zwift device 0x{DeviceType:X2}",
    };
}
