using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class GattExplorerViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;

    public ObservableCollection<GattServiceInfo> Services { get; } = new();

    private bool _isDiscovering;
    public bool IsDiscovering
    {
        get => _isDiscovering;
        private set => SetProperty(ref _isDiscovering, value);
    }

    private GattCharacteristicInfo? _selectedCharacteristic;
    public GattCharacteristicInfo? SelectedCharacteristic
    {
        get => _selectedCharacteristic;
        set => SetProperty(ref _selectedCharacteristic, value);
    }

    public AsyncRelayCommand DiscoverCommand { get; }

    public GattExplorerViewModel(IBleConnectionService connection, IAppLogService log)
    {
        _connection = connection;
        _log = log;
        DiscoverCommand = new AsyncRelayCommand(DiscoverAsync, () => _connection.State == ConnectionState.Connected);
        _connection.StateChanged += (_, _) => Application.Current?.Dispatcher.Invoke(DiscoverCommand.RaiseCanExecuteChanged);
    }

    public async Task DiscoverAsync()
    {
        IsDiscovering = true;
        try
        {
            var services = await _connection.DiscoverServicesAsync();
            Application.Current?.Dispatcher.Invoke(() =>
            {
                Services.Clear();
                foreach (var s in services) Services.Add(s);
            });
        }
        finally
        {
            IsDiscovering = false;
        }
    }
}
