using BlueForge.Common;

namespace BlueForge.Models;

/// <summary>A saved/sent packet kept in Packet History, resend/favorite/rename-able.</summary>
public sealed class PacketHistoryItem : ViewModelBase
{
    public required byte[] Data { get; init; }
    public required DateTimeOffset SentAt { get; init; }

    public string Hex => HexUtils.ToHexString(Data);

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private bool _isFavorite;
    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }
}
