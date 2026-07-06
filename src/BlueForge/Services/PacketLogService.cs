using BlueForge.Models;

namespace BlueForge.Services;

public sealed class PacketLogService : IPacketLogService
{
    private readonly List<PacketEntry> _packets = new();
    private readonly object _lock = new();

    public event EventHandler<PacketEntry>? PacketAdded;

    public IReadOnlyList<PacketEntry> Packets
    {
        get { lock (_lock) { return _packets.ToList(); } }
    }

    public void Add(PacketEntry entry)
    {
        lock (_lock) { _packets.Add(entry); }
        PacketAdded?.Invoke(this, entry);
    }

    public void Clear()
    {
        lock (_lock) { _packets.Clear(); }
    }
}
