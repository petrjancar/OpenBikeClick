using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Logging;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The Status page: the Controller card, the MyWhoosh card, the message bars and the live log, in the approved
/// wording (docs/ui-design/README.md, winui-app design D8). Everything is recomputed from the runtime on the
/// UI thread, so each message disappears when its cause is gone.
/// </summary>
public sealed class StatusViewModel : ObservableObject
{
    public const string ControllerUnit = ActivityLog.ControllerUnit;
    public const string ChooseControllerLine = "Choose your Zwift Click V2 (right unit) to start.";
    public const string ChooseControllerAction = "Choose controller";
    public const string AsleepLine = "Press any button on it to wake it.";
    public const string WaitingForConnectLine = "Press Connect when you are ready to ride.";
    public const string ConnectAction = "Connect";
    public const string OpenMyWhooshLine = "On MyWhoosh's pairing screen, search for OpenBikeControl devices and accept OpenBikeClick.";
    public const string ConnectFailedMessage = ControllerSession.ConnectFailedMessage;
    public const string MyWhooshRunningHint = "MyWhoosh is running.";
    public const string MyWhooshNotInstalledHint = "MyWhoosh is not installed.";
    public const string OpenMyWhooshFailedTitle = "Could not open MyWhoosh";
    public const string OpenMyWhooshFailedMessage = "Start it from the Start menu.";
    public const string FirewallTitle = "MyWhoosh has not connected yet.";
    public const string FirewallMessage = "If MyWhoosh's search for OpenBikeControl devices doesn't find OpenBikeClick, check that Windows Firewall allows OpenBikeClick on private networks.";

    private readonly IBridgeRuntime _runtime;
    private readonly IAppActions _actions;
    private readonly IMyWhooshApp _myWhooshApp;
    private readonly TimeProvider _time;
    private StatusCard _controller;
    private StatusCard _myWhoosh;
    private MyWhooshState _myWhooshState;
    private bool _openMyWhooshFailed;
    private IReadOnlyList<MessageBarModel> _messages = [];

    public StatusViewModel(IBridgeRuntime runtime, ActivityList log, IUiDispatcher dispatcher, IAppActions actions, IMyWhooshApp myWhooshApp, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(myWhooshApp);
        ArgumentNullException.ThrowIfNull(time);
        _runtime = runtime;
        _actions = actions;
        _myWhooshApp = myWhooshApp;
        _time = time;
        Log = log;
        ChooseControllerCommand = new RelayCommand(actions.ShowDevices);
        ConnectCommand = new AsyncRelayCommand(runtime.ConnectAsync);
        OpenMyWhooshCommand = new AsyncRelayCommand(OpenMyWhooshAsync, () => _myWhooshState == MyWhooshState.NotRunning);
        MessageActionCommand = new RelayCommand<MessageBarModel>(RunMessageAction);
        _controller = ControllerCardFor();
        _myWhoosh = MyWhooshCardFor();
        myWhooshApp.StateChanged += (_, _) => dispatcher.Post(Refresh);
        _myWhooshState = myWhooshApp.State;
        _messages = MessagesFor();
        runtime.Event += (_, _) => dispatcher.Post(Refresh);
    }

    public StatusCard Controller
    {
        get => _controller;
        private set
        {
            if (SetProperty(ref _controller, value))
            {
                OnPropertyChanged(nameof(IsChooseControllerAction));
                OnPropertyChanged(nameof(IsConnectAction));
            }
        }
    }

    public StatusCard MyWhoosh
    {
        get => _myWhoosh;
        private set => SetProperty(ref _myWhoosh, value);
    }

    /// <summary>Errors first, then warnings, then the firewall hint.</summary>
    public IReadOnlyList<MessageBarModel> Messages
    {
        get => _messages;
        private set
        {
            if (!_messages.SequenceEqual(value))
            {
                _messages = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>The live log, newest first.</summary>
    public ActivityList Log { get; }

    public IRelayCommand ChooseControllerCommand { get; }

    /// <summary>The card's button is "Choose controller", shown while no controller is chosen.</summary>
    public bool IsChooseControllerAction => _controller.Action == ChooseControllerAction;

    /// <summary>The card's button is "Connect", shown while the app waits for a manual connect (manual-connect design D3).</summary>
    public bool IsConnectAction => _controller.Action == ConnectAction;

    /// <summary>Connects the remembered controller while the app waits for the user.</summary>
    public IAsyncRelayCommand ConnectCommand { get; }

    /// <summary>Why "Open MyWhoosh" is disabled, shown next to it; empty while it is enabled.</summary>
    public string OpenMyWhooshHint => _myWhooshState switch
    {
        MyWhooshState.Running => MyWhooshRunningHint,
        MyWhooshState.NotInstalled => MyWhooshNotInstalledHint,
        _ => "",
    };

    /// <summary>Starts MyWhoosh. Disabled while it runs, is not installed, or is being started.</summary>
    public IAsyncRelayCommand OpenMyWhooshCommand { get; }

    /// <summary>Runs a message bar's action: open Bluetooth settings or try again.</summary>
    public IRelayCommand<MessageBarModel> MessageActionCommand { get; }

    /// <summary>Reads the runtime and MyWhoosh's state again; called on the UI thread for every event of either.</summary>
    public void Refresh()
    {
        if (_myWhooshApp.State is var state && state != _myWhooshState)
        {
            _myWhooshState = state;
            OnPropertyChanged(nameof(OpenMyWhooshHint));
            OpenMyWhooshCommand.NotifyCanExecuteChanged();
        }

        if (_runtime.IsClientConnected || _myWhooshState == MyWhooshState.Running)
        {
            _openMyWhooshFailed = false;
        }

        Controller = ControllerCardFor();
        MyWhoosh = MyWhooshCardFor();
        Messages = MessagesFor();
    }

    private static string Port(ListenResult? listen) =>
        listen is { } l ? string.Create(CultureInfo.InvariantCulture, $"Advertised as OpenBikeClick · port {l.Port}") : "Not advertised";

    private async Task OpenMyWhooshAsync()
    {
        _openMyWhooshFailed = false;
        Messages = MessagesFor();
        _openMyWhooshFailed = !await _myWhooshApp.OpenAsync().ConfigureAwait(true);
        Refresh();
    }

    private void RunMessageAction(MessageBarModel? message)
    {
        switch (message?.Action)
        {
            case MessageAction.OpenBluetoothSettings:
                _actions.OpenBluetoothSettings();
                break;
            case MessageAction.TryAgain:
                _runtime.Retry();
                break;
        }
    }

    private StatusCard ControllerCardFor()
    {
        var address = _runtime.Target is { } a ? BluetoothAddress.Format(a) : "";
        var battery = _runtime.BatteryPercent is { } b ? string.Create(CultureInfo.InvariantCulture, $"Battery {b} %") : null;
        return _runtime.LinkState switch
        {
            ControllerLinkState.NoController => new(CardTone.None, "No controller", ChooseControllerLine, "", Action: ChooseControllerAction),
            ControllerLinkState.WaitingForConnect => new(CardTone.Idle, "Not connected", ControllerUnit, WaitingForConnectLine, Action: ConnectAction),
            ControllerLinkState.Unavailable when _runtime.Adapter == BluetoothAdapterState.Missing => new(CardTone.Error, "Unavailable", "No Bluetooth adapter", ""),
            ControllerLinkState.Unavailable => new(CardTone.Error, "Unavailable", ControllerUnit, "Bluetooth is off"),
            ControllerLinkState.Connecting => new(CardTone.Busy, "Connecting…", ControllerUnit, address),
            ControllerLinkState.Asleep => new(CardTone.Idle, "Asleep", AsleepLine, address),
            ControllerLinkState.Ready => new(CardTone.Ok, "Connected", ControllerUnit, address, battery),
            ControllerLinkState.HandshakeFailed => new(CardTone.Warning, "Connected", ControllerUnit, "Handshake not answered", battery),
            _ => new(CardTone.Error, "Not connected", ControllerUnit, address),
        };
    }

    private StatusCard MyWhooshCardFor()
    {
        var listen = _runtime.Listen;
        if (_runtime.IsClientConnected)
        {
            return _runtime.ClientAppInfo switch
            {
                { SupportsShifting: false, SupportsSteering: false } info => new(CardTone.Warning, "Connected", $"{info.AppId} · version {info.AppVersion}", "Reported buttons do not include shifting or steering"),
                { SupportsShifting: false } info => new(CardTone.Warning, "Connected", $"{info.AppId} · version {info.AppVersion}", "Reported buttons do not include shift up or shift down"),
                { SupportsSteering: false } info => new(CardTone.Warning, "Connected", $"{info.AppId} · version {info.AppVersion}", "Reported buttons do not include steer left or steer right"),
                { } info => new(CardTone.Ok, "Connected", $"{info.AppId} · version {info.AppVersion}", Port(listen)),
                null => new(CardTone.Ok, "Connected", "Waiting for its App Info", Port(listen)),
            };
        }

        var line1 = _runtime.FirewallHintShown && _runtime.ServerStartedAt is { } since
            ? $"Waiting since {TimeZoneInfo.ConvertTime(since, _time.LocalTimeZone).ToString("HH:mm", CultureInfo.InvariantCulture)}"
            : OpenMyWhooshLine;
        return new(CardTone.Idle, "Waiting for MyWhoosh", line1, Port(listen));
    }

    private List<MessageBarModel> MessagesFor()
    {
        var messages = new List<MessageBarModel>();
        var unavailable = _runtime.LinkState == ControllerLinkState.Unavailable || _runtime.Adapter != BluetoothAdapterState.On;
        if (unavailable && _runtime.Adapter == BluetoothAdapterState.Missing)
        {
            messages.Add(new(MessageSeverity.Error, "No Bluetooth adapter found", "OpenBikeClick needs Bluetooth LE to reach the controller."));
        }
        else if (unavailable && _runtime.Adapter == BluetoothAdapterState.Off)
        {
            messages.Add(new(MessageSeverity.Error, "Bluetooth is off", "Turn it on to connect the controller.", MessageAction.OpenBluetoothSettings));
        }

        if (_runtime.LinkState == ControllerLinkState.ConnectFailed)
        {
            messages.Add(new(MessageSeverity.Error, "", ConnectFailedMessage, MessageAction.TryAgain));
        }

        if (_openMyWhooshFailed)
        {
            messages.Add(new(MessageSeverity.Error, OpenMyWhooshFailedTitle, OpenMyWhooshFailedMessage));
        }

        if (_runtime.LinkState == ControllerLinkState.HandshakeFailed)
        {
            messages.Add(new(MessageSeverity.Warning, ControllerSession.HandshakeFailedMessage, "Buttons may still work. The bytes received are in the log."));
        }

        if (_runtime.Listen is { PreferredPortInUse: true } listen)
        {
            messages.Add(new(
                MessageSeverity.Warning,
                string.Create(CultureInfo.InvariantCulture, $"Port {listen.PreferredPort} is in use"),
                string.Create(CultureInfo.InvariantCulture, $"Using port {listen.Port} instead. MyWhoosh finds the new port by itself.")));
        }

        if (_runtime.IsClientConnected && _runtime.ClientAppInfo is { SupportsShifting: false })
        {
            messages.Add(new(MessageSeverity.Warning, ObcServer.NoShiftSupportWarning, "Shifts are still sent."));
        }

        if (_runtime.IsClientConnected && _runtime.ClientAppInfo is { SupportsSteering: false })
        {
            messages.Add(new(MessageSeverity.Warning, ObcServer.NoSteeringSupportWarning, "Steering is still sent."));
        }

        if (_runtime.FirewallHintShown)
        {
            messages.Add(new(MessageSeverity.Info, FirewallTitle, FirewallMessage));
        }

        return messages;
    }
}
