using OpenBikeClick.Core.Click;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Core.Tests.Click;

/// <summary>Replays the real Click V2 captures (Fixtures/ClickV2/README.md) through the decoder and edge detector.</summary>
public class CaptureReplayTests
{
    private const string RightButtons = "right-buttons-and-idle-drop.log";
    private const string RightPlain = "right-handshake-plain.log";
    private const string RightExtended = "right-handshake-extended.log";
    private const string RightReset = "right-idle-reset.log";
    private const string LeftButtons = "left-buttons.log";
    private const string RightFast = "right-fast-presses.log";

    public static TheoryData<string> AllCaptures => [RightButtons, RightPlain, RightExtended, RightReset, LeftButtons, RightFast];

    [Fact]
    public void Right_unit_presses_are_decoded_in_order_without_loss_or_duplicates()
    {
        var presses = Capture.Load(RightButtons).Presses();

        ClickV2Buttons[] expected =
        [
            ClickV2Buttons.Y, ClickV2Buttons.B, ClickV2Buttons.A, ClickV2Buttons.Z, ClickV2Buttons.Plus,
            ClickV2Buttons.Y,
            .. Enumerable.Repeat(ClickV2Buttons.B, 12),
            ClickV2Buttons.A,
            ClickV2Buttons.Y,
        ];
        Assert.Equal(expected, presses);
    }

    [Theory]
    [InlineData(ClickV2Buttons.Y, ButtonAction.ShiftUp)]
    [InlineData(ClickV2Buttons.B, ButtonAction.ShiftDown)]
    [InlineData(ClickV2Buttons.A, ButtonAction.SteerRight)]
    [InlineData(ClickV2Buttons.Z, ButtonAction.SteerLeft)]
    [InlineData(ClickV2Buttons.Plus, ButtonAction.None)]
    public void Each_right_unit_button_maps_to_its_action(ClickV2Buttons button, ButtonAction action)
    {
        Assert.Contains(button, Capture.Load(RightButtons).Presses());
        Assert.Equal(action, ButtonAssignment.ActionFor(button));
    }

    [Fact]
    public void Every_press_has_exactly_one_release()
    {
        var events = Capture.Load(RightButtons).ButtonEvents();

        Assert.Equal(
            events.Count(e => e.Kind == ButtonEventKind.Press),
            events.Count(e => e.Kind == ButtonEventKind.Release));
    }

    [Fact]
    public void Holding_y_with_repeated_frames_gives_one_press_and_one_release()
    {
        var capture = Capture.Load(RightButtons);
        var holdStart = DateTimeOffset.Parse("2026-12-10T21:37:39.000Z", System.Globalization.CultureInfo.InvariantCulture);
        var holdEnd = holdStart.AddSeconds(5);

        var repeats = capture.Where(RawDirection.Notification, ClickUuids.Async)
            .Count(r => r.Timestamp >= holdStart && r.Timestamp < holdEnd && ClickMessageDecoder.Decode(r.Data) == new ButtonStateMessage(ClickV2Buttons.Y));
        var events = capture.ButtonEvents().Where(e => e.ReceivedAt >= holdStart && e.ReceivedAt < holdEnd).ToList();

        Assert.True(repeats > 30, $"expected the controller to repeat the held state, saw {repeats} frames");
        Assert.Collection(
            events,
            e => Assert.Equal((ClickV2Buttons.Y, ButtonEventKind.Press), (e.Button, e.Kind)),
            e => Assert.Equal((ClickV2Buttons.Y, ButtonEventKind.Release), (e.Button, e.Kind)));
        Assert.True(events[1].ReceivedAt - events[0].ReceivedAt > TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void Fast_b_series_gives_one_press_and_one_release_per_state_change()
    {
        var start = DateTimeOffset.Parse("2026-12-10T21:37:49.000Z", System.Globalization.CultureInfo.InvariantCulture);
        var events = Capture.Load(RightButtons).ButtonEvents()
            .Where(e => e.ReceivedAt >= start && e.ReceivedAt < start.AddSeconds(6))
            .ToList();

        Assert.All(events, e => Assert.Equal(ClickV2Buttons.B, e.Button));
        Assert.Equal(12, events.Count(e => e.Kind == ButtonEventKind.Press));
        Assert.Equal(12, events.Count(e => e.Kind == ButtonEventKind.Release));
    }

    [Fact]
    public void Left_unit_buttons_are_decoded_and_map_to_no_action()
    {
        var presses = Capture.Load(LeftButtons).Presses();

        Assert.Equal([ClickV2Buttons.Up, ClickV2Buttons.Down, ClickV2Buttons.Right, ClickV2Buttons.Left, ClickV2Buttons.Minus], presses);
        Assert.All(presses, button => Assert.Equal(ButtonAction.None, ButtonAssignment.ActionFor(button)));
    }

    [Theory]
    [InlineData(RightButtons, ControllerModel.ClickV2, ControllerSide.Right, true)]
    [InlineData(LeftButtons, ControllerModel.ClickV2, ControllerSide.Left, false)]
    public void Advertisements_identify_model_side_and_support(string capture, ControllerModel model, ControllerSide side, bool supported)
    {
        foreach (var advertisement in Capture.Load(capture).Where(RawDirection.Advertisement))
        {
            var data = advertisement.Data;
            var identity = ZwiftAdvertisementClassifier.Classify((ushort)(data[0] | (data[1] << 8)), data.AsSpan(2));

            Assert.NotNull(identity);
            Assert.Equal((model, side, supported), (identity.Model, identity.Side, identity.IsSupported));
        }
    }

    [Theory]
    [MemberData(nameof(AllCaptures))]
    public void Every_message_decodes_without_errors(string capture)
    {
        Assert.DoesNotContain(Capture.Load(capture).Messages(), message => message is MalformedMessage);
    }

    [Theory]
    [MemberData(nameof(AllCaptures))]
    public void Every_handshake_is_answered_on_sync_tx(string capture)
    {
        var loaded = Capture.Load(capture);
        var handshakes = loaded.Where(RawDirection.Write).Count(w => w.Data.AsSpan().StartsWith("RideOn"u8));
        var replies = loaded.Where(RawDirection.Indication, ClickUuids.SyncTx).Count(i => ClickCommands.IsHandshakeReply(i.Data));

        Assert.True(handshakes > 0);
        Assert.Equal(handshakes, replies);
    }

    [Fact]
    public void Plain_handshake_reply_echoes_the_command()
    {
        var reply = Capture.Load(RightPlain).Where(RawDirection.Indication, ClickUuids.SyncTx).First();

        Assert.Equal(ClickCommands.HandshakePlain.Bytes.ToArray(), reply.Data);
    }

    [Theory]
    [MemberData(nameof(AllCaptures))]
    public void Only_documented_commands_were_written_and_only_to_sync_rx(string capture)
    {
        ClickCommand[] commands =
        [
            ClickCommands.HandshakeDefault, ClickCommands.HandshakePlain,
            ClickCommands.HandshakeExtendedFirst, ClickCommands.HandshakeExtendedSecond, ClickCommands.Reset,
        ];

        Assert.All(Capture.Load(capture).Where(RawDirection.Write), write =>
        {
            Assert.Equal(ClickUuids.SyncRx.ToString(), write.Source);
            Assert.Contains(commands, command => command.Bytes.Span.SequenceEqual(write.Data));
        });
    }

    [Fact]
    public void Right_unit_drops_the_link_about_65_seconds_after_the_last_button_message()
    {
        var capture = Capture.Load(RightButtons);
        var drop = Assert.Single(capture.Where(RawDirection.Disconnect));
        var lastButtonMessage = capture.Where(RawDirection.Notification, ClickUuids.Async)
            .Last(r => r.Timestamp < drop.Timestamp && ClickMessageDecoder.Decode(r.Data) is ButtonStateMessage);

        var idle = drop.Timestamp - lastButtonMessage.Timestamp;

        Assert.InRange(idle.TotalSeconds, 60, 70);
    }

    [Fact]
    public void Idle_reset_drops_the_link_and_the_controller_advertises_again_without_a_press()
    {
        var records = Capture.Load(RightReset).Records;
        var resets = records.Select((r, i) => (Record: r, Index: i)).Where(x => x.Record.Direction == RawDirection.Write && x.Record.Data is [0x18]).ToList();

        Assert.Equal(5, resets.Count);
        foreach (var (reset, index) in resets)
        {
            var drop = records.Skip(index).First(r => r.Direction == RawDirection.Disconnect);
            var advertisement = records.Skip(index).First(r => r.Direction == RawDirection.Advertisement);

            Assert.InRange((drop.Timestamp - reset.Timestamp).TotalSeconds, 0, 7);
            Assert.InRange((advertisement.Timestamp - reset.Timestamp).TotalSeconds, 0, 7);
        }
    }

    [Fact]
    public void Every_reported_b_press_in_the_fast_series_becomes_one_shift()
    {
        // About 20 fast presses and about 10 steady ones were made; the controller reported 18 and 5
        // (design D11). Every reported press must reach the events: none lost, none duplicated.
        var events = Capture.Load(RightFast).ButtonEvents();
        var split = DateTimeOffset.Parse("2026-12-10T22:06:37.000Z", System.Globalization.CultureInfo.InvariantCulture);

        Assert.All(events, e => Assert.Equal(ClickV2Buttons.B, e.Button));
        Assert.Equal(18, events.Count(e => e.Kind == ButtonEventKind.Press && e.ReceivedAt < split));
        Assert.Equal(5, events.Count(e => e.Kind == ButtonEventKind.Press && e.ReceivedAt >= split));
        Assert.Equal(23, events.Count(e => e.Kind == ButtonEventKind.Release));
    }

    [Fact]
    public void Reported_presses_last_at_least_one_reporting_tick()
    {
        // Within a burst, button messages arrive on a tick of about 45 ms multiples, so every reported
        // press except the first of a burst lasts at least about 88 ms (design D11).
        var events = Capture.Load(RightFast).ButtonEvents();
        var durations = events.Where(e => e.Kind == ButtonEventKind.Press)
            .Zip(events.Where(e => e.Kind == ButtonEventKind.Release), (press, release) => release.ReceivedAt - press.ReceivedAt)
            .ToList();

        Assert.Equal(2, durations.Count(d => d < TimeSpan.FromMilliseconds(50)));
        Assert.All(durations.Where(d => d >= TimeSpan.FromMilliseconds(50)), d => Assert.InRange(d.TotalMilliseconds, 85, 140));
    }
}
