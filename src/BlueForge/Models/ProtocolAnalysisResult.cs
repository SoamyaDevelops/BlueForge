namespace BlueForge.Models;

/// <summary>A single finding produced by the Protocol Analyzer heuristics engine.</summary>
public sealed class ProtocolAnalysisFinding
{
    public required string Category { get; init; } // Header, Checksum, Command ID, Length byte, Repeated pattern
    public required string Description { get; init; }
    public required double ConfidencePercent { get; init; }
}
