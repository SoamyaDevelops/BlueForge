using System.Collections.ObjectModel;

namespace BlueForge.Models;

/// <summary>Read-only projection of a discovered GATT characteristic and its properties.</summary>
public sealed class GattCharacteristicInfo
{
    public required Guid Uuid { get; init; }
    public required Guid ParentServiceUuid { get; init; }
    public string DisplayName => GattUuidNames.Resolve(Uuid);
    public bool CanWrite { get; init; }
    public bool CanWriteWithoutResponse { get; init; }
    public bool CanNotify { get; init; }
    public bool CanIndicate { get; init; }
    public bool CanRead { get; init; }
    public string PropertiesSummary { get; init; } = string.Empty;
    public ObservableCollection<GattDescriptorInfo> Descriptors { get; } = new();
}
