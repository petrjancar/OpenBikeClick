namespace OpenBikeClick.Presentation;

/// <summary>
/// The app's entry among the programs Windows starts when the user signs in. Its members throw an
/// <see cref="IOException"/>, <see cref="UnauthorizedAccessException"/> or
/// <see cref="System.Security.SecurityException"/> when Windows refuses.
/// </summary>
public interface IStartupEntry
{
    /// <summary>The command Windows runs at sign-in; null when there is none.</summary>
    string? ReadCommand();

    /// <summary>What Windows noted when the user turned the entry on or off in Windows Settings; null when nothing.</summary>
    byte[]? ReadApproval();

    /// <summary>Sets the command, or removes it when <paramref name="command"/> is null.</summary>
    void WriteCommand(string? command);

    /// <summary>Removes what Windows noted, which allows the start again.</summary>
    void RemoveApproval();
}
