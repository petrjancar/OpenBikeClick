namespace OpenBikeClick.Core.Tests.TestSupport;

internal static class Hex
{
    /// <summary>Parses "23 08 FF" style hex into bytes.</summary>
    public static byte[] Parse(string hex) => Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal));
}
