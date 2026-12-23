using System.Globalization;
using System.IO;
using System.Text;

namespace Курсовой_проект.Logic;

public record CsvPacketRow(
    DateTime Timestamp,
    string SourceIp,
    int? SourcePort,
    string DestIp,
    int? DestPort,
    string Protocol,
    int Length,
    int Ttl,
    string? Flags,
    string Payload);

public static class CsvImporter
{
    public static List<CsvPacketRow> Load(string path)
    {
        var rows = new List<CsvPacketRow>();
        var lines = File.ReadAllLines(path);

        if (lines.Length == 0)
            return rows;

        int start = lines[0].Contains("SourceIp", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        for (int i = start; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0)
                continue;

            var parts = SplitLine(line);
            if (parts.Length < 9)
                continue;

            if (!DateTime.TryParse(parts[0], CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var timestamp))
                timestamp = DateTime.Now;

            string sourceIp = parts[1];
            int? sourcePort = ParsePort(parts[2]);
            string destIp = parts[3];
            int? destPort = ParsePort(parts[4]);
            string protocol = parts[5];
            int length = int.TryParse(parts[6], out var len) ? len : 0;
            int ttl = int.TryParse(parts[7], out var t) ? t : 64;
            string? flags = string.IsNullOrWhiteSpace(parts[8]) ? null : parts[8];
            string payload = parts.Length > 9 ? parts[9] : "";

            rows.Add(new CsvPacketRow(
                timestamp, sourceIp, sourcePort, destIp, destPort,
                protocol, length, ttl, flags, payload));
        }

        return rows;
    }

    private static int? ParsePort(string value)
    {
        return int.TryParse(value, out var port) ? port : null;
    }

    private static string[] SplitLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        foreach (char c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result.ToArray();
    }
}