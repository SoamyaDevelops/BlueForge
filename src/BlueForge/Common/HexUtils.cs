using System.Globalization;
using System.Text;

namespace BlueForge.Common;

/// <summary>
/// Helpers for converting between hex strings, byte arrays, ASCII and binary representations.
/// No assumptions about any BLE protocol are made here - purely generic data transforms.
/// </summary>
public static class HexUtils
{
    /// <summary>
    /// Parses a loosely formatted hex string (spaces, dashes, "0x" prefixes, newlines allowed)
    /// into a byte array. Throws FormatException on invalid input.
    /// </summary>
    public static byte[] ParseHex(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return Array.Empty<byte>();

        var cleaned = new StringBuilder();
        foreach (var token in input.Split(new[] { ' ', '\t', '\r', '\n', ',', '-' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var t = token.Trim();
            if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) t = t[2..];
            cleaned.Append(t);
        }

        var hex = cleaned.ToString();
        if (hex.Length % 2 != 0)
            throw new FormatException("Hex string must contain an even number of hex digits.");

        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = byte.Parse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
        return bytes;
    }

    public static bool TryParseHex(string input, out byte[] bytes)
    {
        try
        {
            bytes = ParseHex(input);
            return true;
        }
        catch
        {
            bytes = Array.Empty<byte>();
            return false;
        }
    }

    public static string ToHexString(IReadOnlyList<byte> bytes, string separator = " ")
    {
        if (bytes.Count == 0) return string.Empty;
        var sb = new StringBuilder(bytes.Count * 3);
        for (int i = 0; i < bytes.Count; i++)
        {
            if (i > 0) sb.Append(separator);
            sb.Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    public static string ToAsciiString(IReadOnlyList<byte> bytes)
    {
        var sb = new StringBuilder(bytes.Count);
        foreach (var b in bytes)
        {
            sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '.');
        }
        return sb.ToString();
    }

    public static string ToBinaryString(IReadOnlyList<byte> bytes, string separator = " ")
    {
        var sb = new StringBuilder(bytes.Count * 9);
        for (int i = 0; i < bytes.Count; i++)
        {
            if (i > 0) sb.Append(separator);
            sb.Append(Convert.ToString(bytes[i], 2).PadLeft(8, '0'));
        }
        return sb.ToString();
    }

    public static byte[] AsciiToBytes(string ascii) => Encoding.ASCII.GetBytes(ascii);
}
