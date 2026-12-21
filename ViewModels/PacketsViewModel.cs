using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using Курсовой_проект.Logic;
using Курсовой_проект.Models;

namespace Курсовой_проект.ViewModels;

public record ProtocolStat(string Name, int Count, double Percent);

public partial class PacketsViewModel : ObservableObject
{
    private readonly List<Packet> _all = new();

    public ObservableCollection<Packet> Packets { get; } = new();
    public ObservableCollection<string> ProtocolFilters { get; } = new();
    public ObservableCollection<ProtocolStat> Stats { get; } = new();

    [ObservableProperty] private string selectedProtocolFilter = "Все";
    [ObservableProperty] private string searchIp = "";
    [ObservableProperty] private Packet? selectedPacket;
    [ObservableProperty] private string packetDetails = "Выберите пакет в таблице";
    [ObservableProperty] private string hexDump = "";
    [ObservableProperty] private string foundText = "";
    [ObservableProperty] private string totalText = "";

    public PacketsViewModel()
    {
        LoadTestData();
        UpdateSummary();
        ApplyFilter();
    }

    partial void OnSelectedProtocolFilterChanged(string value) => ApplyFilter();
    partial void OnSearchIpChanged(string value) => ApplyFilter();

    partial void OnSelectedPacketChanged(Packet? value)
    {
        if (value is null)
        {
            PacketDetails = "Выберите пакет в таблице";
            HexDump = "";
            return;
        }
        PacketDetails = PacketDecoder.Decode(value);
        HexDump = PacketDecoder.HexDump(value.Payload);
    }

    private void ApplyFilter()
    {
        IEnumerable<Packet> q = _all;

        if (SelectedProtocolFilter != "Все")
            q = q.Where(p => p.ProtocolName == SelectedProtocolFilter);

        if (!string.IsNullOrWhiteSpace(SearchIp))
        {
            string s = SearchIp.Trim();
            q = q.Where(p => p.SourceIp.Contains(s) || p.DestIp.Contains(s));
        }

        Packets.Clear();
        foreach (var p in q) Packets.Add(p);
        FoundText = $"Найдено: {Packets.Count} из {_all.Count}";
    }

    private void UpdateSummary()
    {
        Stats.Clear();
        foreach (var g in _all.GroupBy(p => p.ProtocolName).OrderByDescending(g => g.Count()))
            Stats.Add(new ProtocolStat(g.Key, g.Count(), g.Count() * 100.0 / _all.Count));

        long bytes = _all.Sum(p => (long)p.Length);
        TotalText = $"Всего: {_all.Count} пакетов, {bytes / 1024.0:F1} КБ";
    }

    // Временные тестовые данные: на шаге 4 заменим на данные из БД
    private void LoadTestData()
    {
        var protocols = new[]
        {
            new Protocol { Id = 1, Name = "TCP",  Layer = 4 },
            new Protocol { Id = 2, Name = "UDP",  Layer = 4 },
            new Protocol { Id = 3, Name = "ICMP", Layer = 3 },
            new Protocol { Id = 4, Name = "DNS",  Layer = 7, DefaultPort = 53 },
            new Protocol { Id = 5, Name = "HTTP", Layer = 7, DefaultPort = 80 },
        };

        ProtocolFilters.Add("Все");
        foreach (var pr in protocols) ProtocolFilters.Add(pr.Name);

        var templates = new (int proto, string ip, int? port, string? flags, string payload)[]
        {
            (0, "93.184.216.34", 443, "SYN", ""),
            (0, "93.184.216.34", 443, "ACK", ""),
            (1, "192.168.0.1", 5353, null, "hello"),
            (2, "192.168.0.1", null, null, "abcdefgh"),
            (3, "8.8.8.8", 53, null, "example.com"),
            (4, "93.184.216.34", 80, "PSH, ACK", "GET /index.html HTTP/1.1"),
        };

        var rnd = new Random(42);
        var time = DateTime.Today.AddHours(10);

        for (int i = 1; i <= 60; i++)
        {
            var t = templates[rnd.Next(templates.Length)];
            var pr = protocols[t.proto];
            time = time.AddMilliseconds(rnd.Next(100, 900));
            var payload = Encoding.ASCII.GetBytes(t.payload);

            _all.Add(new Packet
            {
                Id = i,
                ProtocolId = pr.Id,
                Protocol = pr,
                Timestamp = time,
                SourceIp = "192.168.0.5",
                DestIp = t.ip,
                SourcePort = t.port is null ? null : rnd.Next(49152, 65535),
                DestPort = t.port,
                Length = 54 + payload.Length,
                Ttl = rnd.Next(2) == 0 ? 64 : 128,
                Flags = t.flags,
                Payload = payload
            });
        }
    }
}