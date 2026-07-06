using System.IO;
using System.Text;
using System.Text.Json;
using BlueForge.Models;

namespace BlueForge.Services;

public sealed class ExportService : IExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task ExportPacketsAsTxtAsync(IEnumerable<PacketEntry> packets, string filePath)
    {
        var sb = new StringBuilder();
        foreach (var p in packets)
        {
            sb.AppendLine($"[{p.TimestampDisplay}] {p.Direction,-3} len={p.Length,-4} HEX={p.Hex}  ASCII={p.Ascii}");
        }
        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
    }

    public async Task ExportPacketsAsJsonAsync(IEnumerable<PacketEntry> packets, string filePath)
    {
        var exportable = packets.Select(p => new
        {
            timestamp = p.Timestamp,
            direction = p.Direction.ToString(),
            length = p.Length,
            hex = p.Hex,
            ascii = p.Ascii,
            binary = p.Binary,
            characteristic = p.SourceCharacteristicUuid
        });
        var json = JsonSerializer.Serialize(exportable, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
    }

    public async Task ExportLogsAsTxtAsync(IEnumerable<LogEntry> logs, string filePath)
    {
        var sb = new StringBuilder();
        foreach (var l in logs) sb.AppendLine(l.Display);
        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
    }
}
