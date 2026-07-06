using BlueForge.Models;

namespace BlueForge.Services;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

/// <summary>
/// Owns the lifetime of a BluetoothLEDevice connection: connect/disconnect, GATT discovery,
/// characteristic write, and notification subscription. Never assumes any protocol semantics -
/// it just exposes raw byte access to whichever characteristics are discovered.
/// </summary>
public interface IBleConnectionService : IDisposable
{
    event EventHandler<ConnectionState>? StateChanged;
    event EventHandler<PacketEntry>? PacketReceived;
    event EventHandler<PacketEntry>? PacketSent;

    ConnectionState State { get; }
    bool AutoReconnectEnabled { get; set; }

    Task<bool> ConnectAsync(ulong bluetoothAddress);
    Task DisconnectAsync();

    Task<IReadOnlyList<GattServiceInfo>> DiscoverServicesAsync();

    /// <summary>Subscribes to notifications on the given characteristic (by service+characteristic UUID).</summary>
    Task<bool> SubscribeNotificationsAsync(Guid serviceUuid, Guid characteristicUuid);
    Task<bool> UnsubscribeNotificationsAsync(Guid serviceUuid, Guid characteristicUuid);

    /// <summary>Writes raw bytes using WriteWithoutResponse to the given characteristic.</summary>
    Task<bool> WriteWithoutResponseAsync(Guid serviceUuid, Guid characteristicUuid, byte[] data);

    /// <summary>Writes raw bytes using Write (with response) to the given characteristic.</summary>
    Task<bool> WriteWithResponseAsync(Guid serviceUuid, Guid characteristicUuid, byte[] data);
}
