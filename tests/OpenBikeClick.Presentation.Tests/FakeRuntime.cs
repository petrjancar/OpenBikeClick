using OpenBikeClick.Core.Controllers;
using OpenBikeClick.Core.Obc;
using OpenBikeClick.Core.Runtime;
using OpenBikeClick.Core.Tests.TestSupport;

namespace OpenBikeClick.Presentation.Tests;

/// <summary>A runtime whose state the test sets; <see cref="Changed"/> raises an event as the real one would.</summary>
internal sealed class FakeRuntime : IBridgeRuntime
{
    public event EventHandler<RuntimeEvent>? Event;

    public FakeTransport FakeTransport { get; } = new();

    public IControllerTransport Transport => FakeTransport;

    public ControllerLinkState LinkState { get; set; } = ControllerLinkState.NoController;

    public BluetoothAdapterState Adapter { get; set; } = BluetoothAdapterState.On;

    public ulong? Target { get; set; }

    public int? BatteryPercent { get; set; }

    public ListenResult? Listen { get; set; } = new(47811, 47811, PreferredPortInUse: false);

    public DateTimeOffset? ServerStartedAt { get; set; }

    public bool IsClientConnected { get; set; }

    public ObcAppInfo? ClientAppInfo { get; set; }

    public bool FirewallHintShown { get; set; }

    public int Retries { get; private set; }

    public List<ulong?> Targets { get; } = [];

    public void Changed() => Event?.Invoke(this, new LinkStateEvent(DateTimeOffset.UnixEpoch, LinkState, Target));

    /// <summary>When set, SetTargetAsync waits for it, as the real runtime waits for the old link to close.</summary>
    public TaskCompletionSource? TargetGate { get; set; }

    public async Task SetTargetAsync(ulong? address)
    {
        Targets.Add(address);
        if (TargetGate is { } gate)
        {
            await gate.Task;
        }

        Target = address;
    }

    public int Connects { get; private set; }

    public Task ConnectAsync()
    {
        Connects++;
        return Task.CompletedTask;
    }

    public void Retry() => Retries++;
}

/// <summary>Records what view models ask the shell to do.</summary>
internal sealed class RecordingActions : IAppActions
{
    public List<string> Calls { get; } = [];

    public void OpenBluetoothSettings() => Calls.Add("bluetooth settings");

    public void ShowDevices() => Calls.Add("devices");

    public void OpenFolder(string path) => Calls.Add($"folder {path}");

    public void OpenWebPage(Uri address) => Calls.Add($"web {address.AbsoluteUri}");

    public void ShowWindow() => Calls.Add("show window");

    public void Quit() => Calls.Add("quit");
}

/// <summary>Windows' startup entry of the app, kept in memory.</summary>
internal sealed class FakeStartupEntry : IStartupEntry
{
    public string? Command { get; set; }

    public byte[]? Approval { get; set; }

    /// <summary>When set, Windows refuses every change with it.</summary>
    public Exception? Refusal { get; set; }

    public Exception? ReadFailure { get; set; }

    public string? ReadCommand() => ReadFailure is { } failure ? throw failure : Command;

    public byte[]? ReadApproval() => ReadFailure is { } failure ? throw failure : Approval;

    public void WriteCommand(string? command)
    {
        ThrowIfRefused();
        Command = command;
    }

    public void RemoveApproval()
    {
        ThrowIfRefused();
        Approval = null;
    }

    private void ThrowIfRefused()
    {
        if (Refusal is { } refusal)
        {
            throw refusal;
        }
    }
}

/// <summary>A notification area that refuses the icon when the test says so.</summary>
internal sealed class FakeNotificationAreaIcon : INotificationAreaIcon
{
    public event EventHandler? OpenRequested;

    public event EventHandler? QuitRequested;

    /// <summary>When set, Windows refuses the icon.</summary>
    public bool Refused { get; set; }

    public bool IsShown { get; private set; }

    public int ShowCalls { get; private set; }

    public bool Show()
    {
        ShowCalls++;
        IsShown = !Refused;
        return IsShown;
    }

    public void Hide() => IsShown = false;

    public void ChooseOpen() => OpenRequested?.Invoke(this, EventArgs.Empty);

    public void ChooseQuit() => QuitRequested?.Invoke(this, EventArgs.Empty);
}

/// <summary>A MyWhoosh app whose state the test sets; <see cref="Become"/> reports a change as Windows would.</summary>
internal sealed class FakeMyWhooshApp : IMyWhooshApp
{
    public event EventHandler? StateChanged;

    public MyWhooshState State { get; private set; } = MyWhooshState.NotRunning;

    public int Opened { get; private set; }

    /// <summary>When set, OpenAsync waits for it, as the real app takes a moment to start.</summary>
    public TaskCompletionSource<bool>? Gate { get; set; }

    public bool CanStart { get; set; } = true;

    public void Become(MyWhooshState state)
    {
        State = state;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task<bool> OpenAsync()
    {
        Opened++;
        return Gate?.Task ?? Task.FromResult(CanStart);
    }
}

/// <summary>Holds posted work until the test runs it, to check view models wait for the UI thread.</summary>
internal sealed class QueuedDispatcher : IUiDispatcher
{
    private readonly Queue<Action> _work = new();

    public int Pending => _work.Count;

    public void Post(Action action) => _work.Enqueue(action);

    public void RunAll()
    {
        while (_work.TryDequeue(out var action))
        {
            action();
        }
    }
}
