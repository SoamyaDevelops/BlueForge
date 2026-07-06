using System.Collections.ObjectModel;
using System.Windows;
using BlueForge.Common;
using BlueForge.Models;
using BlueForge.Services;

namespace BlueForge.ViewModels;

public sealed class ProtocolAnalyzerViewModel : ViewModelBase
{
    private readonly IProtocolAnalyzerService _analyzer;
    private readonly IPacketLogService _packetLog;

    public ObservableCollection<ProtocolAnalysisFinding> Findings { get; } = new();

    public RelayCommand AnalyzeCommand { get; }

    public ProtocolAnalyzerViewModel(IProtocolAnalyzerService analyzer, IPacketLogService packetLog)
    {
        _analyzer = analyzer;
        _packetLog = packetLog;
        AnalyzeCommand = new RelayCommand(RunAnalysis);
    }

    private void RunAnalysis()
    {
        var results = _analyzer.Analyze(_packetLog.Packets);
        Application.Current?.Dispatcher.Invoke(() =>
        {
            Findings.Clear();
            foreach (var f in results) Findings.Add(f);
        });
    }
}
