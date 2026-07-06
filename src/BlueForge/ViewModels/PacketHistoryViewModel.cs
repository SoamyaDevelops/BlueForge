using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Configuration;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class PacketHistoryViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;

    public ObservableCollection<PacketHistoryItem> History { get; } = new();

    private PacketHistoryItem? _selectedItem;
    public PacketHistoryItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public AsyncRelayCommand ResendCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand ToggleFavoriteCommand { get; }

    public PacketHistoryViewModel(IBleConnectionService connection)
    {
        _connection = connection;
        ResendCommand = new AsyncRelayCommand(ResendAsync, () => SelectedItem is not null && _connection.State == ConnectionState.Connected);
        DeleteCommand = new RelayCommand(() =>
        {
            if (SelectedItem is not null) History.Remove(SelectedItem);
        }, () => SelectedItem is not null);
        ToggleFavoriteCommand = new RelayCommand(() =>
        {
            if (SelectedItem is not null) SelectedItem.IsFavorite = !SelectedItem.IsFavorite;
        }, () => SelectedItem is not null);
    }

    public void AddSentPacket(byte[] data)
    {
        var item = new PacketHistoryItem
        {
            Data = data,
            SentAt = DateTimeOffset.Now,
            Name = $"Packet {History.Count + 1}"
        };
        Application.Current?.Dispatcher.Invoke(() => History.Insert(0, item));
    }

    private async Task ResendAsync()
    {
        if (SelectedItem is null) return;
        await _connection.WriteWithoutResponseAsync(TargetDevice.ServiceUuid, TargetDevice.WriteCharacteristicUuid, SelectedItem.Data);
    }
}
