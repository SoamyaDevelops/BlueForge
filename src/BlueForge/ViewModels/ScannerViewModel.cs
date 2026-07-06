using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Configuration;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class ScannerViewModel : ViewModelBase
{
    private readonly IBleScannerService _scanner;
    private readonly IAppLogService _log;

    public ObservableCollection<DeviceInfoModel> Devices { get; } = new();

    private bool _isScanning;
    public bool IsScanning
    {
        get => _isScanning;
        private set => SetProperty(ref _isScanning, value);
    }

    private bool _filterByTargetName = true;
    public bool FilterByTargetName
    {
        get => _filterByTargetName;
        set => SetProperty(ref _filterByTargetName, value);
    }

    private DeviceInfoModel? _selectedDevice;
    public DeviceInfoModel? SelectedDevice
    {
        get => _selectedDevice;
        set => SetProperty(ref _selectedDevice, value);
    }

    public string TargetName => TargetDevice.AdvertisementName;

    public RelayCommand StartScanCommand { get; }
    public RelayCommand StopScanCommand { get; }
    public RelayCommand ClearCommand { get; }
    public event EventHandler<DeviceInfoModel>? ConnectRequested;

    public RelayCommand ConnectSelectedCommand { get; }

    public ScannerViewModel(IBleScannerService scanner, IAppLogService log)
    {
        _scanner = scanner;
        _log = log;

        StartScanCommand = new RelayCommand(StartScan, () => !IsScanning);
        StopScanCommand = new RelayCommand(StopScan, () => IsScanning);
        ClearCommand = new RelayCommand(() => Devices.Clear());
        ConnectSelectedCommand = new RelayCommand(() =>
        {
            if (SelectedDevice is not null) ConnectRequested?.Invoke(this, SelectedDevice);
        }, () => SelectedDevice is not null);

        _scanner.DeviceDiscovered += OnDeviceDiscovered;
    }

    private void StartScan()
    {
        Devices.Clear();
        _scanner.Start(FilterByTargetName ? TargetDevice.AdvertisementName : null);
        IsScanning = true;
        RaiseCanExecuteChanged();
    }

    private void StopScan()
    {
        _scanner.Stop();
        IsScanning = false;
        RaiseCanExecuteChanged();
    }

    private void OnDeviceDiscovered(object? sender, DeviceInfoModel device)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            var existing = Devices.FirstOrDefault(d => d.BluetoothAddress == device.BluetoothAddress);
            if (existing is not null)
            {
                existing.Rssi = device.Rssi;
                existing.LastSeen = device.LastSeen;
                existing.Name = device.Name;
            }
            else
            {
                Devices.Add(device);
            }
        });
    }

    public void RequestConnect(DeviceInfoModel device) => ConnectRequested?.Invoke(this, device);

    private void RaiseCanExecuteChanged()
    {
        StartScanCommand.RaiseCanExecuteChanged();
        StopScanCommand.RaiseCanExecuteChanged();
    }
}
