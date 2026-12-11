namespace OpenBikeClick.Presentation.Tests;

public sealed class InlineDispatcherTests
{
    [Fact]
    public void PostedWorkRunsAtOnce()
    {
        var dispatcher = new InlineDispatcher();
        var ran = false;

        dispatcher.Post(() => ran = true);

        Assert.True(ran);
        Assert.Equal(1, dispatcher.Posted);
    }
}
