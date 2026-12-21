using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    public class Packet
    {
        public int Id { get; set; }
        public int CaptureId { get; set; }
        public int ProtocolId { get; set; }
        public DateTime Timestamp { get; set; }
        public string SourceIp { get; set; } = "";
        public string DestIp { get; set; } = "";
        public int? SourcePort { get; set; }
        public int? DestPort { get; set; }
        public int Length { get; set; }
        public int Ttl { get; set; }
        public string? Flags { get; set; }
        public byte[] Payload { get; set; } = Array.Empty<byte>();

        public Capture? Capture { get; set; }
        public Protocol? Protocol { get; set; }

        public string Source => SourcePort is null ? SourceIp : $"{SourceIp}:{SourcePort}";
        public string Destination => DestPort is null ? DestIp : $"{DestIp}:{DestPort}";
        public string ProtocolName => Protocol?.Name ?? "";
    }
}
