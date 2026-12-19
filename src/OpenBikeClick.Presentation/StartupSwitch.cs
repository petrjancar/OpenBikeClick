using System.Security;
using OpenBikeClick.Core.Logging;

namespace OpenBikeClick.Presentation;

/// <summary>
/// Whether Windows starts this app when the user signs in (start-with-windows design D1, D2). Windows holds the state;
/// the app keeps no copy, so the two cannot disagree.
/// </summary>
public sealed class StartupSwitch(IStartupEntry entry, string programPath, ActivityLog log, TimeProvider time)
{
    /// <summary>The option Windows passes, which tells the app that the user did not start it.</summary>
    public const string StartupOption = "--startup";

    /// <summary>Whether Windows will start this program file at the next sign-in; false when that cannot be read.</summary>
    public bool IsOn
    {
        get
        {
            try
            {
                return StartsThisApp(entry.ReadCommand()) && !IsTurnedOffInWindows(entry.ReadApproval());
            }
            catch (Exception exception) when (IsRefusal(exception))
            {
                return false;
            }
        }
    }

    public static bool IsStartedByWindows(IEnumerable<string> args) => args.Contains(StartupOption);

    /// <summary>Turns the start on or off; when Windows refuses, the log says why and <see cref="IsOn"/> what applies.</summary>
    public void Set(bool on)
    {
        try
        {
            entry.WriteCommand(on ? $"\"{programPath}\" {StartupOption}" : null);
            entry.RemoveApproval();
        }
        catch (Exception exception) when (IsRefusal(exception))
        {
            log.Add(new ActivityEntry(time.GetUtcNow(), ActivityKind.Warning, "Start with Windows could not be changed", exception.Message));
        }
    }

    /// <summary>Windows marks an entry the user turned off with an odd first byte; it does not document this.</summary>
    private static bool IsTurnedOffInWindows(byte[]? approval) => approval is [var first, ..] && first % 2 == 1;

    private static bool IsRefusal(Exception exception) => exception is IOException or UnauthorizedAccessException or SecurityException;

    /// <summary>Compares the program of the command, quoted or not, whatever its options.</summary>
    private bool StartsThisApp(string? command)
    {
        if (command is null)
        {
            return false;
        }

        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            return end > 0 && command[1..end].Equals(programPath, StringComparison.OrdinalIgnoreCase);
        }

        return command.Equals(programPath, StringComparison.OrdinalIgnoreCase)
            || command.StartsWith(programPath + " ", StringComparison.OrdinalIgnoreCase);
    }
}
