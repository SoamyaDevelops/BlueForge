using BlueForge.Common;

namespace BlueForge.Models;

/// <summary>Represents a discovered BLE advertisement, shown in the Scanner list.</summary>
public sealed class DeviceInfoModel : ViewModelBase
{
    public required ulong BluetoothAddress { get; init; }

    public string MacAddress => FormatMac(BluetoothAddress);

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private short _rssi;
    public short Rssi
    {
        get => _rssi;
        set => SetProperty(ref _rssi, value);
    }

    private DateTimeOffset _lastSeen;
    public DateTimeOffset LastSeen
    {
        get => _lastSeen;
        set => SetProperty(ref _lastSeen, value);
    }

    private bool _isConnectable;
    public bool IsConnectable
    {
        get => _isConnectable;
        set => SetProperty(ref _isConnectable, value);
    }

    private static string FormatMac(ulong address)
    {
        var bytes = BitConverter.GetBytes(address);
        return string.Join(":", new[] { bytes[5], bytes[4], bytes[3], bytes[2], bytes[1], bytes[0] }
            .Select(b => b.ToString("X2")));
    }
}
