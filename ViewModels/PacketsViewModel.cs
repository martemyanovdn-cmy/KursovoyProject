using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Курсовой_проект.Data;
using Курсовой_проект.Logic;
using Курсовой_проект.Models;
using System.ComponentModel;
using System.Globalization;
using System.Windows;

namespace Курсовой_проект.ViewModels;

public record ProtocolStat(string Name, int Count, double Percent);

public partial class PacketsViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();
    private List<Packet> _all = new();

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
    [ObservableProperty] private string statusText = "";
    [ObservableProperty] private bool isPacketsEmpty;

    public PacketsViewModel()
    {
        LoadProtocolFilters();
        LoadFromDb();

        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    partial void OnSelectedProtocolFilterChanged(string value) => ApplyFilter();
    partial void OnSearchIpChanged(string value) => ApplyFilter();

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&
            NavigationState.Instance.CurrentPage == AppPage.Packets)
        {
            Refresh();
        }
    }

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

    private void LoadProtocolFilters()
    {
        ProtocolFilters.Clear();
        ProtocolFilters.Add("Все");

        var names = _db.Protocols
            .OrderBy(p => p.Name)
            .Select(p => p.Name)
            .ToList();

        foreach (var name in names)
            ProtocolFilters.Add(name);
    }

    private void LoadFromDb()
    {
        _all = _db.Packets
            .Include(p => p.Protocol)
            .OrderBy(p => p.Timestamp)
            .ToList();

        UpdateSummary();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<Packet> q = _all;

        if (!string.IsNullOrWhiteSpace(SelectedProtocolFilter) &&
            SelectedProtocolFilter != "Все")
        {
            q = q.Where(p => p.ProtocolName == SelectedProtocolFilter);
        }

        if (!string.IsNullOrWhiteSpace(SearchIp))
        {
            string s = SearchIp.Trim();
            q = q.Where(p => p.SourceIp.Contains(s) || p.DestIp.Contains(s));
        }

        Packets.Clear();
        foreach (var p in q)
            Packets.Add(p);

        IsPacketsEmpty = Packets.Count == 0;
        FoundText = $"Найдено: {Packets.Count} из {_all.Count}";
    }

    private void UpdateSummary()
    {
        Stats.Clear();

        if (_all.Count == 0)
        {
            TotalText = "Всего: 0 пакетов";
            return;
        }

        foreach (var g in _all.GroupBy(p => p.ProtocolName).OrderByDescending(g => g.Count()))
        {
            double percent = g.Count() * 100.0 / _all.Count;
            Stats.Add(new ProtocolStat(g.Key, g.Count(), percent));
        }

        long bytes = _all.Sum(p => (long)p.Length);
        TotalText = $"Всего: {_all.Count} пакетов, {bytes / 1024.0:F1} КБ";
    }

    [RelayCommand]
    private void Generate()
    {
        try
        {
            var protocols = _db.Protocols.ToList();
            if (protocols.Count == 0)
            {
                StatusText = "В базе нет протоколов";
                return;
            }

            var capture = new Capture
            {
                Name = $"Сессия {DateTime.Now:dd.MM.yyyy HH:mm:ss}",
                CreatedAt = DateTime.Now,
                Source = "Generated",
                Description = "Сгенерированные тестовые пакеты"
            };

            var templates = new (string Proto, string Ip, int? Port, string? Flags, string Payload)[]
            {
                ("TCP",  "93.184.216.34", 443, "SYN", ""),
                ("TCP",  "93.184.216.34", 443, "ACK", ""),
                ("UDP",  "192.168.0.1",   5353, null, "hello"),
                ("ICMP", "192.168.0.1",   null, null, "abcdefgh"),
                ("DNS",  "8.8.8.8",       53,  null, "example.com"),
                ("HTTP", "93.184.216.34", 80,  "PSH, ACK", "GET /index.html HTTP/1.1"),
            };

            var rnd = new Random();
            var time = DateTime.Now;
            var packets = new List<Packet>();

            for (int i = 0; i < 100; i++)
            {
                var t = templates[rnd.Next(templates.Length)];
                var protocol = protocols.First(p => p.Name == t.Proto);
                var payload = Encoding.ASCII.GetBytes(t.Payload);
                time = time.AddMilliseconds(rnd.Next(100, 900));

                packets.Add(new Packet
                {
                    Capture = capture,
                    Protocol = protocol,
                    Timestamp = time,
                    SourceIp = "192.168.0.5",
                    DestIp = t.Ip,
                    SourcePort = t.Port is null ? null : rnd.Next(49152, 65535),
                    DestPort = t.Port,
                    Length = 54 + payload.Length,
                    Ttl = rnd.Next(2) == 0 ? 64 : 128,
                    Flags = t.Flags,
                    Payload = payload
                });
            }

            _db.Captures.Add(capture);
            _db.Packets.AddRange(packets);
            _db.SaveChanges();

            LoadFromDb();
            StatusText = $"Сгенерировано {packets.Count} пакетов и сохранено в БД";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка генерации: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ImportCsv()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Импорт пакетов из CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var rows = CsvImporter.Load(dialog.FileName);

            if (rows.Count == 0)
            {
                StatusText = "В файле нет подходящих строк";
                return;
            }

            var capture = new Capture
            {
                Name = $"Импорт {Path.GetFileName(dialog.FileName)}",
                CreatedAt = DateTime.Now,
                Source = "CSV",
                Description = $"Импортировано из {dialog.FileName}"
            };

            var protocols = _db.Protocols.ToList();
            var packets = new List<Packet>();

            foreach (var row in rows)
            {
                string protoName = string.IsNullOrWhiteSpace(row.Protocol)
                    ? "Unknown"
                    : row.Protocol.Trim();

                var protocol = protocols.FirstOrDefault(p =>
                    p.Name.Equals(protoName, StringComparison.OrdinalIgnoreCase));

                if (protocol is null)
                {
                    protocol = new Protocol { Name = protoName, Layer = 0 };
                    _db.Protocols.Add(protocol);
                    protocols.Add(protocol);
                }

                var payload = Encoding.UTF8.GetBytes(row.Payload);

                packets.Add(new Packet
                {
                    Capture = capture,
                    Protocol = protocol,
                    Timestamp = row.Timestamp,
                    SourceIp = row.SourceIp,
                    DestIp = row.DestIp,
                    SourcePort = row.SourcePort,
                    DestPort = row.DestPort,
                    Length = row.Length > 0 ? row.Length : 54 + payload.Length,
                    Ttl = row.Ttl,
                    Flags = row.Flags,
                    Payload = payload
                });
            }

            _db.Captures.Add(capture);
            _db.Packets.AddRange(packets);
            _db.SaveChanges();

            string currentFilter = SelectedProtocolFilter ?? "Все";

            LoadProtocolFilters();

            SelectedProtocolFilter = ProtocolFilters.Contains(currentFilter)
                ? currentFilter
                : "Все";

            LoadFromDb();

            StatusText = $"Импортировано {packets.Count} пакетов из {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка импорта: {ex.Message}";
        }
    }

    [RelayCommand]
    private void DeleteSelected(IList? selected)
    {
        var items = selected?.Cast<Packet>().ToList() ?? new List<Packet>();

        if (items.Count == 0)
        {
            StatusText = "Сначала выберите пакеты в таблице";
            return;
        }

        var result = MessageBox.Show(
            $"Удалить выбранные пакеты ({items.Count} шт.)?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            _db.Packets.RemoveRange(items);
            _db.SaveChanges();

            LoadFromDb();
            StatusText = $"Удалено пакетов: {items.Count}";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка удаления: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Save()
    {
        try
        {
            _db.SaveChanges();
            StatusText = "Изменения сохранены в базе";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка сохранения: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ExportCsv()
    {
        if (Packets.Count == 0)
        {
            StatusText = "Нечего экспортировать: таблица пустая";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Экспорт пакетов в CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"packets_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Timestamp,SourceIp,SourcePort,DestIp,DestPort,Protocol,Length,Ttl,Flags,Payload");

            foreach (var p in Packets)
            {
                string timestamp = p.Timestamp.ToString(
                    "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

                string payload = Encoding.UTF8.GetString(p.Payload);

                sb.Append(timestamp).Append(',');
                sb.Append(Escape(p.SourceIp)).Append(',');
                sb.Append(p.SourcePort?.ToString() ?? "").Append(',');
                sb.Append(Escape(p.DestIp)).Append(',');
                sb.Append(p.DestPort?.ToString() ?? "").Append(',');
                sb.Append(Escape(p.ProtocolName)).Append(',');
                sb.Append(p.Length).Append(',');
                sb.Append(p.Ttl).Append(',');
                sb.Append(Escape(p.Flags)).Append(',');
                sb.Append(Escape(payload));
                sb.AppendLine();
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);

            StatusText = $"Экспортировано {Packets.Count} пакетов в {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка экспорта: {ex.Message}";
        }
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        bool needQuotes = value.Contains(',') ||
                          value.Contains('"') ||
                          value.Contains('\n') ||
                          value.Contains('\r');

        if (!needQuotes)
            return value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    [RelayCommand]
    private void Refresh()
    {
        string currentFilter = SelectedProtocolFilter ?? "Все";

        LoadProtocolFilters();

        SelectedProtocolFilter = ProtocolFilters.Contains(currentFilter)
            ? currentFilter
            : "Все";

        LoadFromDb();
        StatusText = "Список пакетов обновлён";
    }
}