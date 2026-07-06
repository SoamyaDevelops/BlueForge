namespace BlueForge.Configuration;

/// <summary>
/// Known identifiers for the target device used as scan filter / default selections.
/// The app still discovers all services/characteristics dynamically - these constants
/// only pre-select the target in the UI, they are never assumed to define its protocol.
/// </summary>
public static class TargetDevice
{
    public const string AdvertisementName = "BLE_NAME";

    public static readonly Guid ServiceUuid = ParseShortUuid(0xAE00);
    public static readonly Guid WriteCharacteristicUuid = ParseShortUuid(0xAE01);   // Write Without Response
    public static readonly Guid NotifyCharacteristicUuid = ParseShortUuid(0xAE02);  // Notify

    private static Guid ParseShortUuid(ushort shortUuid)
    {
        return new Guid(shortUuid, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB);
    }
}
