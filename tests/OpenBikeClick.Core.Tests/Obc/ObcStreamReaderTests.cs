using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Obc;

public class ObcStreamReaderTests
{
    private const string ZwiftAppInfo = "04 01 05 7A 77 69 66 74 06 31 2E 35 32 2E 30 04 01 02 10 14";
    private static readonly ObcAppInfo Zwift = new("zwift", "1.52.0", [0x01, 0x02, 0x10, 0x14]);

    [Fact]
    public void App_info_in_one_read()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read(Hex.Parse(ZwiftAppInfo));

        Assert.Equal([Zwift], messages);
        Assert.Equal(0, reader.Pending);
    }

    [Fact]
    public void App_info_split_byte_by_byte()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);
        var bytes = Hex.Parse(ZwiftAppInfo);
        var messages = new List<ObcMessage>();

        for (var i = 0; i < bytes.Length; i++)
        {
            var read = reader.Read(bytes.AsSpan(i, 1));
            if (i < bytes.Length - 1)
            {
                Assert.Empty(read);
            }

            messages.AddRange(read);
        }

        Assert.Equal([Zwift], messages);
    }

    [Fact]
    public void Keep_alive_bytes_are_read_one_at_a_time()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read([0x00, 0x00, .. ObcMessages.AppInfo(Zwift)]);

        Assert.Equal([new ObcKeepAlive(), new ObcKeepAlive(), Zwift], messages);
        Assert.Equal(0, reader.Pending);
    }

    [Fact]
    public void Keep_alive_byte_is_unknown_from_the_server()
    {
        var reader = new ObcStreamReader(ObcDirection.ServerToClient);

        var message = Assert.Single(reader.Read([0x00]));

        Assert.IsType<ObcUnreadable>(message);
    }

    [Fact]
    public void Haptic_followed_by_app_info_in_one_read()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read(Hex.Parse("03 01 00 00 " + ZwiftAppInfo));

        Assert.Equal([new ObcHaptic(0x01, 0x00, 0x00), Zwift], messages);
    }

    [Fact]
    public void App_info_with_all_buttons_and_utf8_text()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read(Hex.Parse("04 01 02 C4 8D 01 31 00"));

        Assert.Equal([new ObcAppInfo("č", "1", [])], messages);
    }

    [Fact]
    public void App_info_with_strings_longer_than_32_bytes_is_accepted()
    {
        var info = new ObcAppInfo(new string('a', 40), new string('1', 40), [0x01, 0x02]);
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        Assert.Equal([info], reader.Read(ObcMessages.AppInfo(info)));
    }

    [Fact]
    public void App_info_with_another_format_version_is_unreadable_and_discarded()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read(Hex.Parse("04 02 05 7A 77"));

        var unreadable = Assert.IsType<ObcUnreadable>(Assert.Single(messages));
        Assert.Equal(Hex.Parse("04 02 05 7A 77"), unreadable.Data);
        Assert.Contains("0x02", unreadable.Reason, StringComparison.Ordinal);
        Assert.Equal(0, reader.Pending);
    }

    [Fact]
    public void Unknown_type_is_discarded_and_the_next_read_starts_fresh()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var first = reader.Read(Hex.Parse("7F 01 02 03"));
        var second = reader.Read(Hex.Parse(ZwiftAppInfo));

        var unreadable = Assert.IsType<ObcUnreadable>(Assert.Single(first));
        Assert.Equal(Hex.Parse("7F 01 02 03"), unreadable.Data);
        Assert.Contains("0x7F", unreadable.Reason, StringComparison.Ordinal);
        Assert.Equal([Zwift], second);
    }

    [Fact]
    public void Valid_message_before_unknown_bytes_is_kept()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        var messages = reader.Read(Hex.Parse("03 02 0A 80 EE EE"));

        Assert.Equal(new ObcHaptic(0x02, 0x0A, 0x80), messages[0]);
        Assert.IsType<ObcUnreadable>(messages[1]);
    }

    [Fact]
    public void Button_state_is_unknown_in_the_client_direction()
    {
        var reader = new ObcStreamReader(ObcDirection.ClientToServer);

        Assert.IsType<ObcUnreadable>(Assert.Single(reader.Read(Hex.Parse("01 01 01"))));
    }

    [Fact]
    public void Server_messages_are_split_into_three_byte_messages()
    {
        var reader = new ObcStreamReader(ObcDirection.ServerToClient);

        var messages = reader.Read(Hex.Parse("02 5A 01 01 01 01 01 01 00 02 FF 00"));

        Assert.Equal(
            [
                new ObcDeviceStatus(90, true),
                new ObcButtonState(ObcButtons.ShiftUp, 0x01),
                new ObcButtonState(ObcButtons.ShiftUp, 0x00),
                new ObcDeviceStatus(null, false),
            ],
            messages);
    }

    [Fact]
    public void Server_message_split_across_reads()
    {
        var reader = new ObcStreamReader(ObcDirection.ServerToClient);

        Assert.Empty(reader.Read(Hex.Parse("01 02")));
        Assert.Equal(2, reader.Pending);
        Assert.Equal([new ObcButtonState(ObcButtons.ShiftDown, 0x01)], reader.Read(Hex.Parse("01")));
    }

    [Fact]
    public void Client_messages_are_unknown_in_the_server_direction()
    {
        var reader = new ObcStreamReader(ObcDirection.ServerToClient);

        Assert.IsType<ObcUnreadable>(Assert.Single(reader.Read(Hex.Parse(ZwiftAppInfo))));
    }

    [Fact]
    public void Empty_read_returns_nothing()
    {
        Assert.Empty(new ObcStreamReader(ObcDirection.ServerToClient).Read([]));
    }
}
