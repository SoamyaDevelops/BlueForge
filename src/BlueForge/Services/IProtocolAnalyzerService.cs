using BlueForge.Models;

namespace BlueForge.Services;

/// <summary>
/// Runs generic heuristics over a captured packet set to help a human reverse engineer
/// spot headers, checksums, command IDs, length bytes and repeated patterns.
/// Never assumes protocol semantics - only reports statistical/structural observations.
/// </summary>
public interface IProtocolAnalyzerService
{
    IReadOnlyList<ProtocolAnalysisFinding> Analyze(IReadOnlyList<PacketEntry> packets);
}
