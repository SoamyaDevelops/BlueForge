using BlueForge.Models;

namespace BlueForge.Services;

/// <summary>Wraps BluetoothLEAdvertisementWatcher to discover nearby BLE advertisements.</summary>
public interface IBleScannerService
{
    event EventHandler<DeviceInfoModel>? DeviceDiscovered;
    bool IsScanning { get; }
    void Start(string? nameFilter = null);
    void Stop();
}
