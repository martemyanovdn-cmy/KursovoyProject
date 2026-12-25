
namespace Курсовой_проект.Models
{
    // Класс Packet описывает один сетевой пакет.
    public class Packet
    {
        public int Id { get; set; }

        // Внешний ключ на сессию Capture.
        public int CaptureId { get; set; }

        // Внешний ключ на протокол Protocol.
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

        // Навигационное свойство на сессию.
        public Capture? Capture { get; set; }
        // Навигационное свойство на протокол.
        public Protocol? Protocol { get; set; }

        // Вычисляемое свойство: IP и порт источника.
        // Если порта нет, возвращает только IP.
        public string Source => SourcePort is null ? SourceIp : $"{SourceIp}:{SourcePort}";

        // Вычисляемое свойство: IP и порт назначения.
        public string Destination => DestPort is null ? DestIp : $"{DestIp}:{DestPort}";

        // Вычисляемое свойство: название протокола.
        // Если Protocol не загружен, вернёт пустую строку.
        public string ProtocolName => Protocol?.Name ?? "";
    }
}
