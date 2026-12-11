using OpenBikeClick.Presentation;

namespace OpenBikeClick.Presentation.Tests;

/// <summary>Runs posted work at once, standing in for the UI thread.</summary>
internal sealed class InlineDispatcher : IUiDispatcher
{
    public int Posted { get; private set; }

    public void Post(Action action)
    {
        Posted++;
        action();
    }
}
