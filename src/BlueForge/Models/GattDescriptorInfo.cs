namespace BlueForge.Models;

/// <summary>Read-only projection of a discovered GATT descriptor.</summary>
public sealed class GattDescriptorInfo
{
    public required Guid Uuid { get; init; }
    public string DisplayName => GattUuidNames.Resolve(Uuid);
}
