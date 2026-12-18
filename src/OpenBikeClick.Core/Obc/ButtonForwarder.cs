using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Input;

namespace OpenBikeClick.Core.Obc;

/// <summary>
/// Connects a controller session to the OBC server: assigned buttons become OBC button messages, and the
/// session's readiness and battery become Device Status (FR-3, FR-18, design D9).
/// </summary>
public sealed class ButtonForwarder : IDisposable
{
    private readonly ControllerSession _session;
    private readonly ObcServer _server;

    public ButtonForwarder(ControllerSession session, ObcServer server)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(server);
        _session = session;
        _server = server;
        _session.ButtonChanged += OnButtonChanged;
        _session.StateChanged += OnStateChanged;
        _session.BatteryChanged += OnBatteryChanged;
        UpdateStatus();
    }

    /// <summary>The OBC button for a button action, or <c>null</c> when the action sends nothing.</summary>
    public static byte? ButtonFor(ButtonAction action) => action switch
    {
        ButtonAction.ShiftUp => ObcButtons.ShiftUp,
        ButtonAction.ShiftDown => ObcButtons.ShiftDown,
        ButtonAction.SteerLeft => ObcButtons.SteerLeft,
        ButtonAction.SteerRight => ObcButtons.SteerRight,
        _ => null,
    };

    public void Dispose()
    {
        _session.ButtonChanged -= OnButtonChanged;
        _session.StateChanged -= OnStateChanged;
        _session.BatteryChanged -= OnBatteryChanged;
    }

    /// <summary>Button messages flow after the handshake, and also when it went unanswered (click-reader design).</summary>
    private static bool IsReady(ControllerSessionState state) => state is ControllerSessionState.Ready or ControllerSessionState.HandshakeFailed;

    private void OnButtonChanged(object? sender, ControllerButtonEvent buttonEvent)
    {
        if (ButtonFor(buttonEvent.Action) is { } button)
        {
            _server.SendButton(button, buttonEvent.Event.Kind == ButtonEventKind.Press, buttonEvent.ReceivedTimestamp);
        }
    }

    private void OnStateChanged(object? sender, ControllerSessionState state) => UpdateStatus();

    private void OnBatteryChanged(object? sender, int percent) => UpdateStatus();

    private void UpdateStatus() => _server.SetControllerStatus(_session.BatteryPercent, IsReady(_session.State));
}
