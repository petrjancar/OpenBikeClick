using System.Globalization;

namespace OpenBikeClick.Core.Controllers;

/// <summary>Formats and parses 48-bit Bluetooth addresses as <c>AA:BB:CC:DD:EE:FF</c>.</summary>
public static class BluetoothAddress
{
    private const ulong MaxAddress = 0xFFFF_FFFF_FFFF;

    public static string Format(ulong address)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(address, MaxAddress);

        Span<char> text = stackalloc char[17];
        for (var index = 0; index < 6; index++)
        {
            var octet = (byte)(address >> (8 * (5 - index)));
            octet.TryFormat(text[(index * 3)..], out _, "X2", CultureInfo.InvariantCulture);
            if (index < 5)
            {
                text[(index * 3) + 2] = ':';
            }
        }

        return new string(text);
    }

    /// <summary>Parses six hex octets separated by colons or dashes.</summary>
    public static bool TryParse(string? text, out ulong address)
    {
        address = 0;
        var parts = text?.Split(':', '-');
        if (parts is not { Length: 6 })
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length != 2 || !byte.TryParse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var octet))
            {
                address = 0;
                return false;
            }

            address = (address << 8) | octet;
        }

        return true;
    }
}
