using System.Text;
using Курсовой_проект.Models;

namespace Курсовой_проект.Logic;

public static class PacketDecoder
{
    public static string Decode(Packet p)
    {
        var sb = new StringBuilder();
        string proto = p.ProtocolName;
        string text = Encoding.ASCII.GetString(p.Payload);

        sb.AppendLine("IP");
        sb.AppendLine($"  Источник: {p.SourceIp}");
        sb.AppendLine($"  Назначение: {p.DestIp}");
        sb.AppendLine($"  TTL: {p.Ttl}   Длина: {p.Length} байт");

        if (proto is "TCP" or "HTTP")
        {
            sb.AppendLine("TCP");
            sb.AppendLine($"  Порты: {p.SourcePort} → {p.DestPort}");
            sb.AppendLine($"  Флаги: {p.Flags ?? "-"}");
        }
        else if (proto is "UDP" or "DNS")
        {
            sb.AppendLine("UDP");
            sb.AppendLine($"  Порты: {p.SourcePort} → {p.DestPort}");
        }
        else if (proto == "ICMP")
        {
            sb.AppendLine("ICMP");
            sb.AppendLine("  Тип: проверка связи (ping)");
        }

        if (proto == "DNS") { sb.AppendLine("DNS"); sb.AppendLine($"  Запрос имени: {text}"); }
        if (proto == "HTTP") { sb.AppendLine("HTTP"); sb.AppendLine($"  {text}"); }

        return sb.ToString();
    }

    public static string HexDump(byte[] data)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < data.Length; i += 8)
        {
            var row = data.Skip(i).Take(8).ToArray();
            string hex = string.Join(" ", row.Select(b => b.ToString("X2"))).PadRight(23);
            string ascii = new string(row.Select(b => b >= 32 && b < 127 ? (char)b : '.').ToArray());
            sb.AppendLine($"{i:X4}  {hex}  | {ascii}");
        }
        return sb.ToString();
    }
}