namespace BlueForge.Models;

/// <summary>User-configured brute force sweep parameters. The engine never auto-continues past
/// disconnect/exception/unexpected-notification without the user restarting explicitly.</summary>
public sealed class BruteForceSettings
{
    public BruteForceKeySize KeySize { get; set; } = BruteForceKeySize.OneByte;
    public int DelayMs { get; set; } = 250;
    public ulong RangeStart { get; set; } = 0x00;
    public ulong RangeEnd { get; set; } = 0xFF;

    /// <summary>Optional fixed prefix bytes prepended before the swept value on every packet.</summary>
    public byte[] PrefixBytes { get; set; } = Array.Empty<byte>();

    /// <summary>Optional fixed suffix bytes appended after the swept value on every packet.</summary>
    public byte[] SuffixBytes { get; set; } = Array.Empty<byte>();

    public bool StopOnDisconnect { get; set; } = true;
    public bool StopOnException { get; set; } = true;
    public bool StopOnUnexpectedNotification { get; set; } = false;
}
