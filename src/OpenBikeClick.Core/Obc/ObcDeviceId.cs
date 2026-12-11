using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace OpenBikeClick.Core.Obc;

/// <summary>
/// The TXT record <c>id</c>: 12 lowercase hex characters derived from the PC's machine GUID, so it is the same on
/// every run without a setting and does not reveal the GUID or any hardware address (FR-14, design D7).
/// </summary>
public static class ObcDeviceId
{
    private const string Salt = "OpenBikeClick:";

    /// <summary>Derives the id from the machine GUID, or from the computer name when the GUID is missing.</summary>
    public static string From(string? machineGuid, string computerName)
    {
        var source = string.IsNullOrWhiteSpace(machineGuid) ? computerName : machineGuid.Trim();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(Salt + source));
        return Convert.ToHexStringLower(hash, 0, 6);
    }

    /// <summary>The id of this PC.</summary>
    [ExcludeFromCodeCoverage(Justification = "Registry read; the derivation is tested through From.")]
    public static string ForThisPc()
    {
        using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
        return From(key?.GetValue("MachineGuid") as string, Environment.MachineName);
    }
}
