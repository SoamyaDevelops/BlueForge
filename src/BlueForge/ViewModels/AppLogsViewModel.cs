using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Models;
using BlueForge.Services;
using Microsoft.Win32;

namespace BlueForge.ViewModels;

public sealed class AppLogsViewModel : ViewModelBase
{
    private readonly IAppLogService _log;
    private readonly IExportService _export;

    public ObservableCollection<LogEntry> Entries { get; } = new();

    public RelayCommand ClearCommand { get; }
    public AsyncRelayCommand ExportCommand { get; }

    public AppLogsViewModel(IAppLogService log, IExportService export)
    {
        _log = log;
        _export = export;

        foreach (var e in _log.Entries) Entries.Add(e);
        _log.EntryLogged += (_, e) => Application.Current?.Dispatcher.Invoke(() => Entries.Add(e));

        ClearCommand = new RelayCommand(() =>
        {
            Entries.Clear();
            _log.Clear();
        });

        ExportCommand = new AsyncRelayCommand(async () =>
        {
            var dlg = new SaveFileDialog { Filter = "Text file (*.txt)|*.txt", FileName = "application.log.txt" };
            if (dlg.ShowDialog() == true) await _export.ExportLogsAsTxtAsync(Entries, dlg.FileName);
        });
    }
}
