using System.Collections.ObjectModel;

namespace BlueForge.Models;

/// <summary>Read-only projection of a discovered GATT service, populated by the GATT Explorer.</summary>
public sealed class GattServiceInfo
{
    public required Guid Uuid { get; init; }
    public string DisplayName => GattUuidNames.Resolve(Uuid);
    public ObservableCollection<GattCharacteristicInfo> Characteristics { get; } = new();
}
