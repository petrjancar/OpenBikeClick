using OpenBikeClick.Core.Runtime;

namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>Power events the test raises.</summary>
internal sealed class FakePowerEvents : IPowerEvents
{
    public event EventHandler? Suspending;

    public event EventHandler? Resumed;

    public void Suspend() => Suspending?.Invoke(this, EventArgs.Empty);

    public void Resume() => Resumed?.Invoke(this, EventArgs.Empty);
}
