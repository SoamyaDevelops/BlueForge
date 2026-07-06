using BlueForge.Models;

namespace BlueForge.Services;

/// <summary>Keeps the running in-memory list of all TX/RX packets for the Packet Logger view.</summary>
public interface IPacketLogService
{
    event EventHandler<PacketEntry>? PacketAdded;
    IReadOnlyList<PacketEntry> Packets { get; }
    void Add(PacketEntry entry);
    void Clear();
}
