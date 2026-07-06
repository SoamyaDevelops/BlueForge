using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Models;
using BlueForge.Services;
using Microsoft.Win32;

namespace BlueForge.ViewModels;

public sealed class PacketLoggerViewModel : ViewModelBase
{
    private readonly IBleConnectionService _connection;
    private readonly IPacketLogService _packetLog;
    private readonly IExportService _export;

    public ObservableCollection<PacketEntry> Packets { get; } = new();

    private bool _isPaused;
    public bool IsPaused
    {
        get => _isPaused;
        set => SetProperty(ref _isPaused, value);
    }

    private bool _autoScroll = true;
    public bool AutoScroll
    {
        get => _autoScroll;
        set => SetProperty(ref _autoScroll, value);
    }

    public RelayCommand TogglePauseCommand { get; }
    public RelayCommand ClearCommand { get; }
    public AsyncRelayCommand ExportTxtCommand { get; }
    public AsyncRelayCommand ExportJsonCommand { get; }

    public PacketLoggerViewModel(IBleConnectionService connection, IPacketLogService packetLog, IExportService export)
    {
        _connection = connection;
        _packetLog = packetLog;
        _export = export;

        TogglePauseCommand = new RelayCommand(() => IsPaused = !IsPaused);
        ClearCommand = new RelayCommand(() =>
        {
            Packets.Clear();
            _packetLog.Clear();
        });
        ExportTxtCommand = new AsyncRelayCommand(async () =>
        {
            var dlg = new SaveFileDialog { Filter = "Text file (*.txt)|*.txt", FileName = "packets.txt" };
            if (dlg.ShowDialog() == true) await _export.ExportPacketsAsTxtAsync(Packets, dlg.FileName);
        });
        ExportJsonCommand = new AsyncRelayCommand(async () =>
        {
            var dlg = new SaveFileDialog { Filter = "JSON file (*.json)|*.json", FileName = "packets.json" };
            if (dlg.ShowDialog() == true) await _export.ExportPacketsAsJsonAsync(Packets, dlg.FileName);
        });

        _connection.PacketReceived += (_, p) => AddPacket(p);
        _connection.PacketSent += (_, p) => AddPacket(p);
    }

    private void AddPacket(PacketEntry entry)
    {
        _packetLog.Add(entry);
        if (IsPaused) return;
        Application.Current?.Dispatcher.Invoke(() => Packets.Add(entry));
    }
}
