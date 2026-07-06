using System.Text;
using System.Threading.Tasks;
using BlueForge.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;

namespace BlueForge.Services;

/// <summary>
/// Discovers nearby BLE advertisements using the WinRT BluetoothLEAdvertisementWatcher API.
/// Optionally filters results client-side by advertised local name (e.g. "BLE_NAME").
/// </summary>
public sealed class BleScannerService : IBleScannerService
{
    private readonly IAppLogService _log;
    private BluetoothLEAdvertisementWatcher? _watcher;
    private string? _nameFilter;

    public event EventHandler<DeviceInfoModel>? DeviceDiscovered;
    public bool IsScanning => _watcher?.Status == BluetoothLEAdvertisementWatcherStatus.Started;

    public BleScannerService(IAppLogService log)
    {
        _log = log;
    }

    public void Start(string? nameFilter = null)
    {
        _nameFilter = nameFilter;

        _watcher = new BluetoothLEAdvertisementWatcher
        {
            ScanningMode = BluetoothLEScanningMode.Active
        };
        _watcher.Received += OnAdvertisementReceived;
        _watcher.Stopped += OnWatcherStopped;
        _watcher.Start();

        _log.Info("Scan", string.IsNullOrEmpty(nameFilter)
            ? "BLE scan started (no name filter)."
            : $"BLE scan started, filtering for name containing '{nameFilter}'.");

        _ = EnumeratePairedDevicesAsync(nameFilter);
    }

    private async Task EnumeratePairedDevicesAsync(string? nameFilter)
    {
        try
        {
            var selector = BluetoothLEDevice.GetDeviceSelectorFromPairingState(true);
            var devices = await DeviceInformation.FindAllAsync(selector);
            foreach (var dev in devices)
            {
                if (!string.IsNullOrEmpty(nameFilter) && !dev.Name.Contains(nameFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var bleDevice = await BluetoothLEDevice.FromIdAsync(dev.Id);
                if (bleDevice != null)
                {
                    var deviceModel = new DeviceInfoModel
                    {
                        BluetoothAddress = bleDevice.BluetoothAddress,
                        Name = string.IsNullOrEmpty(bleDevice.Name) ? "(unknown)" : bleDevice.Name,
                        Rssi = 0, 
                        LastSeen = DateTimeOffset.Now,
                        IsConnectable = true 
                    };
                    DeviceDiscovered?.Invoke(this, deviceModel);
                    bleDevice.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            _log.Warning("Scan", $"Error enumerating paired devices: {ex.Message}");
        }
    }

    public void Stop()
    {
        if (_watcher is null) return;
        _watcher.Received -= OnAdvertisementReceived;
        _watcher.Stopped -= OnWatcherStopped;
        if (_watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started)
        {
            _watcher.Stop();
        }
        _watcher = null;
        _log.Info("Scan", "BLE scan stopped.");
    }

    private void OnWatcherStopped(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementWatcherStoppedEventArgs args)
    {
        _log.Info("Scan", $"Advertisement watcher stopped: {args.Error}");
    }

    private void OnAdvertisementReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        var name = args.Advertisement.LocalName;
        if (string.IsNullOrEmpty(name))
        {
            // Fall back to complete/shortened local name section if present.
            foreach (var section in args.Advertisement.DataSections)
            {
                if (section.DataType is 0x08 or 0x09)
                {
                    var reader = Windows.Storage.Streams.DataReader.FromBuffer(section.Data);
                    var bytes = new byte[section.Data.Length];
                    reader.ReadBytes(bytes);
                    name = Encoding.UTF8.GetString(bytes);
                    break;
                }
            }
        }

        if (!string.IsNullOrEmpty(_nameFilter) &&
            (string.IsNullOrEmpty(name) || !name.Contains(_nameFilter, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var device = new DeviceInfoModel
        {
            BluetoothAddress = args.BluetoothAddress
        };
        device.Name = string.IsNullOrEmpty(name) ? "(unknown)" : name;
        device.Rssi = args.RawSignalStrengthInDBm;
        device.LastSeen = args.Timestamp;
        device.IsConnectable = args.AdvertisementType is BluetoothLEAdvertisementType.ConnectableUndirected
            or BluetoothLEAdvertisementType.ConnectableDirected;

        DeviceDiscovered?.Invoke(this, device);
    }
}
