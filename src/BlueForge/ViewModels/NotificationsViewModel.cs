using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Configuration;
using BlueForge.Models;
using BlueForge.Services;
using Microsoft.Win32;

namespace BlueForge.ViewModels;

public sealed class NotificationsViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;
    private readonly IAppLogService _log;
    private readonly IExportService _export;
    private readonly IBruteForceService _bruteForce;

    public ObservableCollection<PacketEntry> Notifications { get; } = new();

    private bool _isSubscribed;
    public bool IsSubscribed
    {
        get => _isSubscribed;
        private set => SetProperty(ref _isSubscribed, value);
    }

    private bool _autoScroll = true;
    public bool AutoScroll
    {
        get => _autoScroll;
        set => SetProperty(ref _autoScroll, value);
    }

    public AsyncRelayCommand SubscribeCommand { get; }
    public AsyncRelayCommand UnsubscribeCommand { get; }
    public RelayCommand ClearCommand { get; }
    public AsyncRelayCommand ExportTxtCommand { get; }
    public AsyncRelayCommand ExportJsonCommand { get; }

    public NotificationsViewModel(IBleConnectionService connection, IAppLogService log, IExportService export, IBruteForceService bruteForce)
    {
        _connection = connection;
        _log = log;
        _export = export;
        _bruteForce = bruteForce;

        SubscribeCommand = new AsyncRelayCommand(SubscribeAsync, () => _connection.State == ConnectionState.Connected && !IsSubscribed);
        UnsubscribeCommand = new AsyncRelayCommand(UnsubscribeAsync, () => IsSubscribed);
        ClearCommand = new RelayCommand(() => Notifications.Clear());
        ExportTxtCommand = new AsyncRelayCommand(async () =>
        {
            var dlg = new SaveFileDialog { Filter = "Text file (*.txt)|*.txt", FileName = "notifications.txt" };
            if (dlg.ShowDialog() == true) await _export.ExportPacketsAsTxtAsync(Notifications, dlg.FileName);
        });
        ExportJsonCommand = new AsyncRelayCommand(async () =>
        {
            var dlg = new SaveFileDialog { Filter = "JSON file (*.json)|*.json", FileName = "notifications.json" };
            if (dlg.ShowDialog() == true) await _export.ExportPacketsAsJsonAsync(Notifications, dlg.FileName);
        });

        _connection.PacketReceived += OnPacketReceived;
        _connection.StateChanged += (_, state) =>
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                if (state != ConnectionState.Connected) IsSubscribed = false;
                SubscribeCommand.RaiseCanExecuteChanged();
                UnsubscribeCommand.RaiseCanExecuteChanged();
            });
        };
    }

    private async Task SubscribeAsync()
    {
        var ok = await _connection.SubscribeNotificationsAsync(TargetDevice.ServiceUuid, TargetDevice.NotifyCharacteristicUuid);
        if (ok)
        {
            IsSubscribed = true;
            SubscribeCommand.RaiseCanExecuteChanged();
            UnsubscribeCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task UnsubscribeAsync()
    {
        await _connection.UnsubscribeNotificationsAsync(TargetDevice.ServiceUuid, TargetDevice.NotifyCharacteristicUuid);
        IsSubscribed = false;
        SubscribeCommand.RaiseCanExecuteChanged();
        UnsubscribeCommand.RaiseCanExecuteChanged();
    }

    private void OnPacketReceived(object? sender, PacketEntry entry)
    {
        // Any RX while a brute force sweep is armed to stop-on-unexpected gets flagged.
        _bruteForce.NotifyUnexpectedNotificationObserved();
        Application.Current?.Dispatcher.Invoke(() => Notifications.Add(entry));
    }
}
