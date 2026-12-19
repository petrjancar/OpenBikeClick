using Microsoft.Win32;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>
/// The app's entry in the registry keys Windows reads at sign-in, for the current user only (start-with-windows design
/// D1, D2). installer/OpenBikeClick.iss removes both values when the app is uninstalled.
/// </summary>
internal sealed class RegistryStartupEntry : IStartupEntry
{
    private const string ValueName = "OpenBikeClick";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Where Windows Settings and Task Manager note that the user turned an entry on or off.</summary>
    private const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public string? ReadCommand() => Read(RunKey) as string;

    public byte[]? ReadApproval() => Read(ApprovalKey) as byte[];

    public void WriteCommand(string? command)
    {
        if (command is null)
        {
            Remove(RunKey);
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public void RemoveApproval() => Remove(ApprovalKey);

    private static object? Read(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(ValueName);
    }

    private static void Remove(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
