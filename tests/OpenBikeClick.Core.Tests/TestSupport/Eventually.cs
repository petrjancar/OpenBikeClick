namespace OpenBikeClick.Core.Tests.TestSupport;

/// <summary>Waits for work running on another thread, such as the supervisor's loop, to reach a condition.</summary>
internal static class Eventually
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public static async Task TrueAsync(Func<bool> condition, string because)
    {
        var started = DateTime.UtcNow;
        while (!condition())
        {
            if (DateTime.UtcNow - started > Limit)
            {
                Assert.Fail($"Timed out waiting until {because}.");
            }

            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
