using System.Collections.ObjectModel;
using BlueForge.Common;

namespace BlueForge.ViewModels;

public sealed class PacketBuilderViewModel : ViewModelBase
{
    private string _hexText = string.Empty;
    public string HexText
    {
        get => _hexText;
        set
        {
            if (SetProperty(ref _hexText, value))
            {
                RecomputeFromHex();
            }
        }
    }

    private string _asciiText = string.Empty;
    public string AsciiText
    {
        get => _asciiText;
        set
        {
            if (SetProperty(ref _asciiText, value))
            {
                RecomputeFromAscii();
            }
        }
    }

    public ObservableCollection<KeyValuePair<string, string>> ChecksumCandidates { get; } = new();

    private bool _isSyncing;

    public RelayCommand RecalculateChecksumsCommand { get; }

    public PacketBuilderViewModel()
    {
        RecalculateChecksumsCommand = new RelayCommand(RecalculateChecksums);
    }

    private void RecomputeFromHex()
    {
        if (_isSyncing) return;
        _isSyncing = true;
        try
        {
            if (HexUtils.TryParseHex(HexText, out var bytes))
            {
                _asciiText = HexUtils.ToAsciiString(bytes);
                OnPropertyChanged(nameof(AsciiText));
                RecalculateChecksums();
            }
        }
        finally { _isSyncing = false; }
    }

    private void RecomputeFromAscii()
    {
        if (_isSyncing) return;
        _isSyncing = true;
        try
        {
            var bytes = HexUtils.AsciiToBytes(AsciiText);
            _hexText = HexUtils.ToHexString(bytes);
            OnPropertyChanged(nameof(HexText));
            RecalculateChecksums();
        }
        finally { _isSyncing = false; }
    }

    private void RecalculateChecksums()
    {
        ChecksumCandidates.Clear();
        if (!HexUtils.TryParseHex(HexText, out var bytes) || bytes.Length == 0) return;

        foreach (var kvp in ChecksumUtils.ComputeAllCandidates(bytes))
        {
            ChecksumCandidates.Add(kvp);
        }
    }
}
