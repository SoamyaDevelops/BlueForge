namespace BlueForge.Common;

/// <summary>
/// Generic checksum/CRC calculators used by the Packet Builder and Protocol Analyzer.
/// These are candidate algorithms tried against captured traffic - the app never assumes
/// which one (if any) the target device actually uses.
/// </summary>
public static class ChecksumUtils
{
    public static byte Xor8(ReadOnlySpan<byte> data)
    {
        byte result = 0;
        foreach (var b in data) result ^= b;
        return result;
    }

    public static byte Sum8(ReadOnlySpan<byte> data)
    {
        int sum = 0;
        foreach (var b in data) sum += b;
        return unchecked((byte)sum);
    }

    public static byte TwosComplementSum8(ReadOnlySpan<byte> data)
    {
        int sum = 0;
        foreach (var b in data) sum += b;
        return unchecked((byte)(0x100 - (sum & 0xFF)));
    }

    /// <summary>Standard CRC-8 (poly 0x07, init 0x00).</summary>
    public static byte Crc8(ReadOnlySpan<byte> data, byte poly = 0x07, byte init = 0x00)
    {
        byte crc = init;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                crc = (byte)((crc & 0x80) != 0 ? (crc << 1) ^ poly : crc << 1);
            }
        }
        return crc;
    }

    /// <summary>CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF).</summary>
    public static ushort Crc16Ccitt(ReadOnlySpan<byte> data, ushort poly = 0x1021, ushort init = 0xFFFF)
    {
        ushort crc = init;
        foreach (var b in data)
        {
            crc ^= (ushort)(b << 8);
            for (int i = 0; i < 8; i++)
            {
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ poly : crc << 1);
            }
        }
        return crc;
    }

    /// <summary>CRC-16/MODBUS (poly 0x8005 reflected, init 0xFFFF).</summary>
    public static ushort Crc16Modbus(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                bool lsb = (crc & 0x0001) != 0;
                crc >>= 1;
                if (lsb) crc ^= 0xA001;
            }
        }
        return crc;
    }

    public static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }
        return ~crc;
    }

    /// <summary>
    /// Tries all built-in algorithms against a payload and returns their computed values,
    /// used by the Protocol Analyzer to guess whether the last byte(s) are a checksum.
    /// </summary>
    public static Dictionary<string, string> ComputeAllCandidates(ReadOnlySpan<byte> data)
    {
        return new Dictionary<string, string>
        {
            ["XOR-8"] = Xor8(data).ToString("X2"),
            ["SUM-8"] = Sum8(data).ToString("X2"),
            ["2's Complement SUM-8"] = TwosComplementSum8(data).ToString("X2"),
            ["CRC-8"] = Crc8(data).ToString("X2"),
            ["CRC-16/CCITT-FALSE"] = Crc16Ccitt(data).ToString("X4"),
            ["CRC-16/MODBUS"] = Crc16Modbus(data).ToString("X4"),
            ["CRC-32"] = Crc32(data).ToString("X8"),
        };
    }
}
