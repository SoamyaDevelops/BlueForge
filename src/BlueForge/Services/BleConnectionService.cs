using System.Collections.Concurrent;
using BlueForge.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace BlueForge.Services;

/// <summary>
/// Concrete BLE GATT client built on the Windows.Devices.Bluetooth WinRT API surface.
/// Handles connect/disconnect, service/characteristic discovery, notification subscription,
/// raw writes, and optional auto-reconnect. Purely mechanical - carries no protocol assumptions.
/// </summary>
public sealed class BleConnectionService : IBleConnectionService
{
    private readonly IAppLogService _log;
    private readonly ConcurrentDictionary<(Guid service, Guid characteristic), GattCharacteristic> _characteristicCache = new();
    private BluetoothLEDevice? _device;
    private ulong _lastAddress;
    private ConnectionState _state = ConnectionState.Disconnected;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private bool _userInitiatedDisconnect;

    public event EventHandler<ConnectionState>? StateChanged;
    public event EventHandler<PacketEntry>? PacketReceived;
    public event EventHandler<PacketEntry>? PacketSent;

    public ConnectionState State
    {
        get => _state;
        private set
        {
            if (_state == value) return;
            _state = value;
            StateChanged?.Invoke(this, value);
        }
    }

    public bool AutoReconnectEnabled { get; set; }

    public BleConnectionService(IAppLogService log)
    {
        _log = log;
    }

    public async Task<bool> ConnectAsync(ulong bluetoothAddress)
    {
        try
        {
            State = ConnectionState.Connecting;
            _lastAddress = bluetoothAddress;
            _userInitiatedDisconnect = false;

            _device = await BluetoothLEDevice.FromBluetoothAddressAsync(bluetoothAddress);
            if (_device is null)
            {
                _log.Error("Connect", $"Failed to acquire BluetoothLEDevice for address {bluetoothAddress:X}.");
                State = ConnectionState.Disconnected;
                return false;
            }

            _device.ConnectionStatusChanged += OnConnectionStatusChanged;

            // Force a service discovery + connection attempt.
            var servicesResult = await _device.GetGattServicesAsync(BluetoothCacheMode.Uncached);
            if (servicesResult.Status != GattCommunicationStatus.Success)
            {
                _log.Error("Connect", $"GATT service discovery failed: {servicesResult.Status}.");
                State = ConnectionState.Disconnected;
                return false;
            }

            _characteristicCache.Clear();
            State = ConnectionState.Connected;
            _log.Success("Connect", $"Connected to device {_device.Name} ({bluetoothAddress:X}).");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error("Connect", $"Exception while connecting: {ex.Message}");
            State = ConnectionState.Disconnected;
            return false;
        }
    }

    public Task DisconnectAsync()
    {
        _userInitiatedDisconnect = true;
        CleanupDevice();
        State = ConnectionState.Disconnected;
        _log.Info("Disconnect", "Device disconnected by user.");
        return Task.CompletedTask;
    }

    private void CleanupDevice()
    {
        if (_device is not null)
        {
            _device.ConnectionStatusChanged -= OnConnectionStatusChanged;
        }
        foreach (var kvp in _characteristicCache)
        {
            try { kvp.Value.ValueChanged -= OnCharacteristicValueChanged; } catch { /* ignore */ }
        }
        _characteristicCache.Clear();
        _device?.Dispose();
        _device = null;
    }

    private async void OnConnectionStatusChanged(BluetoothLEDevice sender, object args)
    {
        if (sender.ConnectionStatus == BluetoothConnectionStatus.Disconnected)
        {
            _log.Warning("Disconnect", "Device connection dropped unexpectedly.");
            State = ConnectionState.Disconnected;

            if (!_userInitiatedDisconnect && AutoReconnectEnabled)
            {
                State = ConnectionState.Reconnecting;
                _log.Info("Reconnect", "Attempting auto-reconnect...");
                await Task.Delay(1000);
                if (!_userInitiatedDisconnect && AutoReconnectEnabled)
                {
                    await ConnectAsync(_lastAddress);
                }
            }
        }
    }

    public async Task<IReadOnlyList<GattServiceInfo>> DiscoverServicesAsync()
    {
        var result = new List<GattServiceInfo>();
        if (_device is null) return result;

        var servicesResult = await _device.GetGattServicesAsync(BluetoothCacheMode.Uncached);
        if (servicesResult.Status != GattCommunicationStatus.Success)
        {
            _log.Error("GATT", $"Failed to enumerate services: {servicesResult.Status}");
            return result;
        }

        foreach (var service in servicesResult.Services)
        {
            var serviceInfo = new GattServiceInfo { Uuid = service.Uuid };

            GattCharacteristicsResult charsResult;
            try
            {
                charsResult = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
            }
            catch (Exception ex)
            {
                _log.Warning("GATT", $"Could not read characteristics of {service.Uuid}: {ex.Message}");
                continue;
            }

            if (charsResult.Status != GattCommunicationStatus.Success) continue;

            foreach (var characteristic in charsResult.Characteristics)
            {
                var props = characteristic.CharacteristicProperties;
                var charInfo = new GattCharacteristicInfo
                {
                    Uuid = characteristic.Uuid,
                    ParentServiceUuid = service.Uuid,
                    CanRead = props.HasFlag(GattCharacteristicProperties.Read),
                    CanWrite = props.HasFlag(GattCharacteristicProperties.Write),
                    CanWriteWithoutResponse = props.HasFlag(GattCharacteristicProperties.WriteWithoutResponse),
                    CanNotify = props.HasFlag(GattCharacteristicProperties.Notify),
                    CanIndicate = props.HasFlag(GattCharacteristicProperties.Indicate),
                    PropertiesSummary = props.ToString()
                };

                _characteristicCache[(service.Uuid, characteristic.Uuid)] = characteristic;

                try
                {
                    var descriptorsResult = await characteristic.GetDescriptorsAsync(BluetoothCacheMode.Uncached);
                    if (descriptorsResult.Status == GattCommunicationStatus.Success)
                    {
                        foreach (var descriptor in descriptorsResult.Descriptors)
                        {
                            charInfo.Descriptors.Add(new GattDescriptorInfo { Uuid = descriptor.Uuid });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _log.Warning("GATT", $"Could not read descriptors of {characteristic.Uuid}: {ex.Message}");
                }

                serviceInfo.Characteristics.Add(charInfo);
            }

            result.Add(serviceInfo);
        }

        _log.Info("GATT", $"Discovered {result.Count} service(s).");
        return result;
    }

    public async Task<bool> SubscribeNotificationsAsync(Guid serviceUuid, Guid characteristicUuid)
    {
        var characteristic = await ResolveCharacteristicAsync(serviceUuid, characteristicUuid);
        if (characteristic is null) return false;

        try
        {
            var status = await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.Notify);

            if (status != GattCommunicationStatus.Success)
            {
                _log.Error("Notify", $"Failed to enable notifications on {characteristicUuid}: {status}");
                return false;
            }

            characteristic.ValueChanged -= OnCharacteristicValueChanged;
            characteristic.ValueChanged += OnCharacteristicValueChanged;
            _log.Success("Notify", $"Subscribed to notifications on {characteristicUuid}.");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error("Notify", $"Exception enabling notifications: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> UnsubscribeNotificationsAsync(Guid serviceUuid, Guid characteristicUuid)
    {
        var characteristic = await ResolveCharacteristicAsync(serviceUuid, characteristicUuid);
        if (characteristic is null) return false;

        try
        {
            var status = await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.None);
            characteristic.ValueChanged -= OnCharacteristicValueChanged;
            _log.Info("Notify", $"Unsubscribed from notifications on {characteristicUuid}.");
            return status == GattCommunicationStatus.Success;
        }
        catch (Exception ex)
        {
            _log.Error("Notify", $"Exception disabling notifications: {ex.Message}");
            return false;
        }
    }

    private void OnCharacteristicValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
    {
        var bytes = new byte[args.CharacteristicValue.Length];
        using var reader = DataReader.FromBuffer(args.CharacteristicValue);
        reader.ReadBytes(bytes);

        var entry = new PacketEntry
        {
            Timestamp = DateTimeOffset.Now,
            Direction = PacketDirection.RX,
            Data = bytes,
            SourceCharacteristicUuid = sender.Uuid.ToString()
        };

        _log.Info("RX", $"{bytes.Length} byte(s) from {sender.Uuid}: {entry.Hex}");
        PacketReceived?.Invoke(this, entry);
    }

    public Task<bool> WriteWithoutResponseAsync(Guid serviceUuid, Guid characteristicUuid, byte[] data)
        => WriteInternalAsync(serviceUuid, characteristicUuid, data, GattWriteOption.WriteWithoutResponse);

    public Task<bool> WriteWithResponseAsync(Guid serviceUuid, Guid characteristicUuid, byte[] data)
        => WriteInternalAsync(serviceUuid, characteristicUuid, data, GattWriteOption.WriteWithResponse);

    private async Task<bool> WriteInternalAsync(Guid serviceUuid, Guid characteristicUuid, byte[] data, GattWriteOption option)
    {
        var characteristic = await ResolveCharacteristicAsync(serviceUuid, characteristicUuid);
        if (characteristic is null)
        {
            _log.Error("Write", $"Characteristic {characteristicUuid} not found.");
            return false;
        }

        await _writeLock.WaitAsync();
        try
        {
            using var writer = new DataWriter();
            writer.WriteBytes(data);
            var buffer = writer.DetachBuffer();

            var status = await characteristic.WriteValueAsync(buffer, option);
            var entry = new PacketEntry
            {
                Timestamp = DateTimeOffset.Now,
                Direction = PacketDirection.TX,
                Data = data,
                SourceCharacteristicUuid = characteristicUuid.ToString()
            };

            if (status == GattCommunicationStatus.Success)
            {
                _log.Success("TX", $"Wrote {data.Length} byte(s) to {characteristicUuid} ({option}): {entry.Hex}");
                PacketSent?.Invoke(this, entry);
                return true;
            }

            _log.Error("Write", $"Write to {characteristicUuid} failed: {status}");
            return false;
        }
        catch (Exception ex)
        {
            _log.Error("Write", $"Exception during write: {ex.Message}");
            return false;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task<GattCharacteristic?> ResolveCharacteristicAsync(Guid serviceUuid, Guid characteristicUuid)
    {
        if (_characteristicCache.TryGetValue((serviceUuid, characteristicUuid), out var cached))
        {
            return cached;
        }

        if (_device is null) return null;

        var servicesResult = await _device.GetGattServicesForUuidAsync(serviceUuid, BluetoothCacheMode.Uncached);
        if (servicesResult.Status != GattCommunicationStatus.Success || servicesResult.Services.Count == 0)
        {
            return null;
        }

        var service = servicesResult.Services[0];
        var charsResult = await service.GetCharacteristicsForUuidAsync(characteristicUuid, BluetoothCacheMode.Uncached);
        if (charsResult.Status != GattCommunicationStatus.Success || charsResult.Characteristics.Count == 0)
        {
            return null;
        }

        var characteristic = charsResult.Characteristics[0];
        _characteristicCache[(serviceUuid, characteristicUuid)] = characteristic;
        return characteristic;
    }

    public void Dispose()
    {
        CleanupDevice();
        _writeLock.Dispose();
    }
}
