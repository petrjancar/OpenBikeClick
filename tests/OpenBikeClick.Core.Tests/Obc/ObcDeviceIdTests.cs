using OpenBikeClick.Core.Obc;

namespace OpenBikeClick.Core.Tests.Obc;

public class ObcDeviceIdTests
{
    private const string Guid = "6f1e2d3c-4b5a-4968-8776-a5b4c3d2e1f0";

    [Fact]
    public void Id_is_twelve_lowercase_hex_characters()
    {
        var id = ObcDeviceId.From(Guid, "RIDER-PC");

        Assert.Matches("^[0-9a-f]{12}$", id);
    }

    [Fact]
    public void Same_machine_gives_the_same_id()
    {
        Assert.Equal(ObcDeviceId.From(Guid, "RIDER-PC"), ObcDeviceId.From(Guid, "OTHER-NAME"));
        Assert.Equal(ObcDeviceId.From(Guid, "RIDER-PC"), ObcDeviceId.From($" {Guid} ", "RIDER-PC"));
    }

    [Fact]
    public void Different_machines_give_different_ids()
    {
        Assert.NotEqual(ObcDeviceId.From(Guid, "RIDER-PC"), ObcDeviceId.From("0a1b2c3d-0000-4000-8000-000000000000", "RIDER-PC"));
    }

    [Fact]
    public void Id_does_not_contain_the_guid()
    {
        var id = ObcDeviceId.From(Guid, "RIDER-PC");

        Assert.DoesNotContain(id, Guid.Replace("-", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_guid_falls_back_to_the_computer_name(string? machineGuid)
    {
        Assert.Equal(ObcDeviceId.From("RIDER-PC", "ignored"), ObcDeviceId.From(machineGuid, "RIDER-PC"));
        Assert.NotEqual(ObcDeviceId.From(machineGuid, "RIDER-PC"), ObcDeviceId.From(machineGuid, "OTHER-PC"));
    }
}
