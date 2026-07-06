namespace BlueForge.Models;

/// <summary>
/// Best-effort friendly-name resolver for well-known Bluetooth SIG UUIDs. Falls back to the
/// raw UUID for proprietary/unknown services and characteristics - the app never guesses
/// meaning for vendor-specific UUIDs like AE00/AE01/AE02.
/// </summary>
public static class GattUuidNames
{
    private static readonly Dictionary<ushort, string> WellKnown = new()
    {
        [0x1800] = "Generic Access",
        [0x1801] = "Generic Attribute",
        [0x180A] = "Device Information",
        [0x180F] = "Battery Service",
        [0x2A00] = "Device Name",
        [0x2A01] = "Appearance",
        [0x2A19] = "Battery Level",
        [0x2A29] = "Manufacturer Name String",
        [0x2A24] = "Model Number String",
        [0x2902] = "Client Characteristic Configuration",
        [0x2901] = "Characteristic User Description",
    };

    public static string Resolve(Guid uuid)
    {
        if (TryGetShortUuid(uuid, out var shortUuid) && WellKnown.TryGetValue(shortUuid, out var name))
        {
            return $"{name} (0x{shortUuid:X4})";
        }

        if (TryGetShortUuid(uuid, out var vendorShort))
        {
            return $"Unknown (0x{vendorShort:X4})";
        }

        return uuid.ToString();
    }

    private static bool TryGetShortUuid(Guid uuid, out ushort shortUuid)
    {
        var bytes = uuid.ToByteArray();
        var baseBytes = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10, 0x00, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB };
        bool matchesBase = true;
        for (int i = 4; i < 16; i++)
        {
            if (bytes[i] != baseBytes[i]) { matchesBase = false; break; }
        }

        if (matchesBase && bytes[2] == 0 && bytes[3] == 0)
        {
            shortUuid = (ushort)((bytes[1] << 8) | bytes[0]);
            return true;
        }

        shortUuid = 0;
        return false;
    }
}
