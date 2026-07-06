using BlueForge.Common;
using BlueForge.Models;

namespace BlueForge.Services;

public sealed class ProtocolAnalyzerService : IProtocolAnalyzerService
{
    public IReadOnlyList<ProtocolAnalysisFinding> Analyze(IReadOnlyList<PacketEntry> packets)
    {
        var findings = new List<ProtocolAnalysisFinding>();
        if (packets.Count == 0) return findings;

        var byDirection = packets.GroupBy(p => p.Direction).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var (direction, group) in byDirection)
        {
            if (group.Count < 2) continue;

            AnalyzeCommonHeader(direction, group, findings);
            AnalyzeLengthByte(direction, group, findings);
            AnalyzeChecksumCandidates(direction, group, findings);
            AnalyzeCommandIdCandidate(direction, group, findings);
        }

        AnalyzeRepeatedPatterns(packets, findings);

        return findings.OrderByDescending(f => f.ConfidencePercent).ToList();
    }

    private static void AnalyzeCommonHeader(PacketDirection direction, List<PacketEntry> group, List<ProtocolAnalysisFinding> findings)
    {
        var minLen = group.Min(p => p.Length);
        if (minLen == 0) return;

        for (int prefixLen = Math.Min(4, minLen); prefixLen >= 1; prefixLen--)
        {
            var candidate = group[0].Data.Take(prefixLen).ToArray();
            var matchCount = group.Count(p => p.Data.Take(prefixLen).SequenceEqual(candidate));
            var ratio = (double)matchCount / group.Count;
            if (ratio >= 0.8)
            {
                findings.Add(new ProtocolAnalysisFinding
                {
                    Category = "Header",
                    Description = $"{direction}: {matchCount}/{group.Count} packets share a {prefixLen}-byte header {HexUtils.ToHexString(candidate)}.",
                    ConfidencePercent = Math.Round(ratio * 100, 1)
                });
                break;
            }
        }
    }

    private static void AnalyzeLengthByte(PacketDirection direction, List<PacketEntry> group, List<ProtocolAnalysisFinding> findings)
    {
        // Check if byte at index 1 (common convention) equals total length, or length - N.
        var candidates = new[] { 0, 1, 2 };
        foreach (var idx in candidates)
        {
            if (group.Any(p => p.Length <= idx)) continue;

            int exactMatches = 0, offsetMatches = 0;
            foreach (var p in group)
            {
                var byteVal = p.Data[idx];
                if (byteVal == p.Length) exactMatches++;
                else if (byteVal == p.Length - idx - 1) offsetMatches++;
            }

            var total = group.Count;
            if (exactMatches / (double)total >= 0.8)
            {
                findings.Add(new ProtocolAnalysisFinding
                {
                    Category = "Length byte",
                    Description = $"{direction}: byte[{idx}] equals total packet length in {exactMatches}/{total} packets.",
                    ConfidencePercent = Math.Round(exactMatches / (double)total * 100, 1)
                });
            }
            else if (offsetMatches / (double)total >= 0.8)
            {
                findings.Add(new ProtocolAnalysisFinding
                {
                    Category = "Length byte",
                    Description = $"{direction}: byte[{idx}] equals remaining payload length in {offsetMatches}/{total} packets.",
                    ConfidencePercent = Math.Round(offsetMatches / (double)total * 100, 1)
                });
            }
        }
    }

    private static void AnalyzeChecksumCandidates(PacketDirection direction, List<PacketEntry> group, List<ProtocolAnalysisFinding> findings)
    {
        var eligiblePackets = group.Where(p => p.Length >= 2).ToList();
        if (eligiblePackets.Count < 2) return;

        var algorithmMatchCounts = new Dictionary<string, int>();

        foreach (var p in eligiblePackets)
        {
            var payload = p.Data.AsSpan(0, p.Length - 1);
            var lastByte = p.Data[^1];
            var candidates = ChecksumUtils.ComputeAllCandidates(payload);

            foreach (var (algo, computedHex) in candidates)
            {
                // Only compare single-byte algorithms against the last byte directly.
                if (computedHex.Length != 2) continue;
                var computed = Convert.ToByte(computedHex, 16);
                if (computed == lastByte)
                {
                    algorithmMatchCounts.TryGetValue(algo, out var c);
                    algorithmMatchCounts[algo] = c + 1;
                }
            }
        }

        foreach (var (algo, count) in algorithmMatchCounts)
        {
            var ratio = (double)count / eligiblePackets.Count;
            if (ratio >= 0.6)
            {
                findings.Add(new ProtocolAnalysisFinding
                {
                    Category = "Checksum",
                    Description = $"{direction}: last byte matches {algo} of preceding bytes in {count}/{eligiblePackets.Count} packets.",
                    ConfidencePercent = Math.Round(ratio * 100, 1)
                });
            }
        }
    }

    private static void AnalyzeCommandIdCandidate(PacketDirection direction, List<PacketEntry> group, List<ProtocolAnalysisFinding> findings)
    {
        // If packets vary but share a header, the byte immediately after the header often acts
        // as a command ID. Heuristic: look at index 1 (post 1-byte header) diversity vs total.
        if (group.Any(p => p.Length < 2)) return;

        var index = 1;
        var distinctValues = group.Select(p => p.Data[index]).Distinct().Count();
        var total = group.Count;

        if (distinctValues >= 2 && distinctValues <= Math.Max(2, total / 2))
        {
            findings.Add(new ProtocolAnalysisFinding
            {
                Category = "Command ID",
                Description = $"{direction}: byte[{index}] takes {distinctValues} distinct value(s) across {total} packets - possible command/opcode field.",
                ConfidencePercent = Math.Round(60.0 + Math.Min(30, (5 - Math.Min(5, distinctValues)) * 6), 1)
            });
        }
    }

    private static void AnalyzeRepeatedPatterns(IReadOnlyList<PacketEntry> packets, List<ProtocolAnalysisFinding> findings)
    {
        var groupedByHex = packets.GroupBy(p => p.Hex)
            .Where(g => g.Count() > 1)
            .OrderByDescending(g => g.Count())
            .Take(5);

        foreach (var g in groupedByHex)
        {
            findings.Add(new ProtocolAnalysisFinding
            {
                Category = "Repeated pattern",
                Description = $"Packet '{g.Key}' repeated {g.Count()} time(s) across the capture.",
                ConfidencePercent = Math.Min(99, 50 + g.Count() * 5)
            });
        }
    }
}
