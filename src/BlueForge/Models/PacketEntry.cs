using BlueForge.Common;

namespace BlueForge.Models;

/// <summary>A single logged packet (sent or received) shown in the Packet Logger / Notifications views.</summary>
public sealed class PacketEntry
{
    public required DateTimeOffset Timestamp { get; init; }
    public required PacketDirection Direction { get; init; }
    public required byte[] Data { get; init; }
    public string? SourceCharacteristicUuid { get; init; }
    public string? Note { get; init; }

    public int Length => Data.Length;
    public string Hex => HexUtils.ToHexString(Data);
    public string Ascii => HexUtils.ToAsciiString(Data);
    public string Binary => HexUtils.ToBinaryString(Data);
    public string TimestampDisplay => Timestamp.ToLocalTime().ToString("HH:mm:ss.fff");
}
