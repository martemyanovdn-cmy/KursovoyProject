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

// Запись статистики по протоколу.
// Name — протокол, Count — сколько пакетов, Percent — доля в процентах.
public record ProtocolStat(string Name, int Count, double Percent);

// ViewModel экрана пакетов.
public partial class PacketsViewModel : ObservableObject
{
    // Контекст базы на время жизни экрана.
    private readonly AppDbContext _db = new();

    // Полный список пакетов без фильтра.
    // Нужен, чтобы фильтровать в памяти и показывать «из скольких».
    private List<Packet> _all = new();

    // Пакеты, которые видны в таблице после фильтра.
    public ObservableCollection<Packet> Packets { get; } = new();

    // Список протоколов для выпадающего фильтра.
    public ObservableCollection<string> ProtocolFilters { get; } = new();

    // Статистика по протоколам для нижней панели.
    public ObservableCollection<ProtocolStat> Stats { get; } = new();

    // Выбранный протокол фильтра. По умолчанию «Все».
    [ObservableProperty] private string selectedProtocolFilter = "Все";

    // Текст поиска по IP.
    [ObservableProperty] private string searchIp = "";

    // Выбранный пакет в таблице.
    [ObservableProperty] private Packet? selectedPacket;

    // Текст расшифровки выбранного пакета.
    [ObservableProperty] private string packetDetails = "Выберите пакет в таблице";

    // HEX/ASCII-дамп выбранного пакета.
    [ObservableProperty] private string hexDump = "";

    // Строка «Найдено: ...».
    [ObservableProperty] private string foundText = "";

    // Строка «Всего: ...».
    [ObservableProperty] private string totalText = "";

    // Статусная строка.
    [ObservableProperty] private string statusText = "";

    // Флаг пустой таблицы.
    [ObservableProperty] private bool isPacketsEmpty;

    public PacketsViewModel()
    {
        // Загружаем список протоколов для фильтра.
        LoadProtocolFilters();
        // Загружаем пакеты из базы.
        LoadFromDb();

        // Подписываемся на смену страницы.
        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    // Вызывается автоматически при изменении SelectedProtocolFilter.
    partial void OnSelectedProtocolFilterChanged(string value) => ApplyFilter();
    partial void OnSearchIpChanged(string value) => ApplyFilter();

    // Обработчик смены страницы.
    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Если изменилась именно CurrentPage И пользователь пришёл на экран пакетов.
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&
            NavigationState.Instance.CurrentPage == AppPage.Packets)
        {
            // Обновляем данные.
            Refresh();
        }
    }

    // Вызывается при выборе пакета в таблице.
    partial void OnSelectedPacketChanged(Packet? value)
    {
        // Если пакет не выбран.
        if (value is null)
        {
            PacketDetails = "Выберите пакет в таблице";
            HexDump = "";
            return;
        }

        // Показываем расшифровку.
        PacketDetails = PacketDecoder.Decode(value);
        // Показываем HEX/ASCII-дамп.
        HexDump = PacketDecoder.HexDump(value.Payload);
    }

    // Загружает названия протоколов для фильтра.
    private void LoadProtocolFilters()
    {
        // Очищаем список.
        ProtocolFilters.Clear();
        // Добавляем пункт «Все».
        ProtocolFilters.Add("Все");

        // Получаем названия протоколов из базы.
        var names = _db.Protocols
            .OrderBy(p => p.Name)
            .Select(p => p.Name)
            .ToList();

        // Добавляем каждое название.
        foreach (var name in names)
            ProtocolFilters.Add(name);
    }

    // Загружает все пакеты из базы.
    private void LoadFromDb()
    {
        // Загружаем пакеты вместе с протоколами.
        _all = _db.Packets
            .Include(p => p.Protocol)
            .OrderBy(p => p.Timestamp)
            .ToList();

        // Обновляем итоговую строку и статистику.
        UpdateSummary();
        // Применяем текущий фильтр.
        ApplyFilter();
    }

    // Применяет фильтр по протоколу и поиск по IP.
    private void ApplyFilter()
    {
        // Начинаем с полного списка.
        IEnumerable<Packet> q = _all;

        // Если выбран не «Все» и фильтр не пустой.
        if (!string.IsNullOrWhiteSpace(SelectedProtocolFilter) &&
            SelectedProtocolFilter != "Все")
        {
            // Оставляем только пакеты выбранного протокола.
            q = q.Where(p => p.ProtocolName == SelectedProtocolFilter);
        }

        // Если введён текст поиска.
        if (!string.IsNullOrWhiteSpace(SearchIp))
        {
            // Убираем пробелы.
            string s = SearchIp.Trim();
            // Ищем по IP источника или назначения.
            q = q.Where(p => p.SourceIp.Contains(s) || p.DestIp.Contains(s));
        }

        // Очищаем таблицу.
        Packets.Clear();
        // Добавляем отфильтрованные пакеты.
        foreach (var p in q)
            Packets.Add(p);

        // Включаем пустое состояние, если ничего не найдено
        IsPacketsEmpty = Packets.Count == 0;
        // Показываем, сколько найдено из общего числа.
        FoundText = $"Найдено: {Packets.Count} из {_all.Count}";
    }

    // Обновляет итоги и статистику по протоколам.
    private void UpdateSummary()
    {
        // Очищаем статистику.
        Stats.Clear();

        // Если пакетов нет.
        if (_all.Count == 0)
        {
            TotalText = "Всего: 0 пакетов";
            return;
        }

        // Группируем пакеты по протоколам.
        foreach (var g in _all.GroupBy(p => p.ProtocolName).OrderByDescending(g => g.Count()))
        {
            // Считаем процент.
            double percent = g.Count() * 100.0 / _all.Count;
            // Добавляем строку статистики.
            Stats.Add(new ProtocolStat(g.Key, g.Count(), percent));
        }
        // Считаем общий объём в байтах.
        long bytes = _all.Sum(p => (long)p.Length);
        // Показываем количество и килобайты.
        TotalText = $"Всего: {_all.Count} пакетов, {bytes / 1024.0:F1} КБ";
    }

    // Команда генерации 100 пакетов.
    [RelayCommand]
    private void Generate()
    {
        try
        {
            // Загружаем протоколы из базы.
            var protocols = _db.Protocols.ToList();
            // Если протоколов нет, генерировать нечего.
            if (protocols.Count == 0)
            {
                StatusText = "В базе нет протоколов";
                return;
            }

            // Создаём новую сессию.
            var capture = new Capture
            {
                Name = $"Сессия {DateTime.Now:dd.MM.yyyy HH:mm:ss}",
                CreatedAt = DateTime.Now,
                Source = "Generated",
                Description = "Сгенерированные тестовые пакеты"
            };

            // Шаблоны пакетов: протокол, IP, порт, флаги, payload.
            var templates = new (string Proto, string Ip, int? Port, string? Flags, string Payload)[]
            {
                ("TCP",  "93.184.216.34", 443, "SYN", ""),
                ("TCP",  "93.184.216.34", 443, "ACK", ""),
                ("UDP",  "192.168.0.1",   5353, null, "hello"),
                ("ICMP", "192.168.0.1",   null, null, "abcdefgh"),
                ("DNS",  "8.8.8.8",       53,  null, "example.com"),
                ("HTTP", "93.184.216.34", 80,  "PSH, ACK", "GET /index.html HTTP/1.1"),
            };

            // Генератор случайных чисел.
            var rnd = new Random();
            // Начальное время.
            var time = DateTime.Now;
            // Список новых пакетов.
            var packets = new List<Packet>();

            // Создаём 100 пакетов.
            for (int i = 0; i < 100; i++)
            {
                // Выбираем случайный шаблон.
                var t = templates[rnd.Next(templates.Length)];
                // Находим протокол по имени.
                var protocol = protocols.First(p => p.Name == t.Proto);
                // Превращаем payload в байты.
                var payload = Encoding.ASCII.GetBytes(t.Payload);
                // Увеличиваем время.
                time = time.AddMilliseconds(rnd.Next(100, 900));

                // Добавляем пакет.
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

            // Добавляем сессию.
            _db.Captures.Add(capture);
            // Добавляем пакеты.
            _db.Packets.AddRange(packets);
            // Сохраняем в базе.
            _db.SaveChanges();

            // Перезагружаем таблицу.
            LoadFromDb();
            StatusText = $"Сгенерировано {packets.Count} пакетов и сохранено в БД";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка генерации: {ex.Message}";
        }
    }

    // Команда импорта CSV.
    [RelayCommand]
    private void ImportCsv()
    {
        // Создаём диалог выбора файла.
        var dialog = new OpenFileDialog
        {
            Title = "Импорт пакетов из CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
        };

        // Если пользователь закрыл диалог, выходим.
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            // Читаем CSV.
            var rows = CsvImporter.Load(dialog.FileName);

            // Если строк нет.
            if (rows.Count == 0)
            {
                // Показываем статус.
                StatusText = "В файле нет подходящих строк";
                return;
            }

            // Создаём сессию импорта.
            var capture = new Capture
            {
                Name = $"Импорт {Path.GetFileName(dialog.FileName)}",
                CreatedAt = DateTime.Now,
                Source = "CSV",
                Description = $"Импортировано из {dialog.FileName}"
            };

            // Загружаем протоколы.
            var protocols = _db.Protocols.ToList();

            // Список пакетов.
            var packets = new List<Packet>();

            // Проходим по строкам CSV.
            foreach (var row in rows)
            {
                // Берём имя протокола или Unknown.
                string protoName = string.IsNullOrWhiteSpace(row.Protocol)
                    ? "Unknown"
                    : row.Protocol.Trim();

                // Ищем протокол без учёта регистра.
                var protocol = protocols.FirstOrDefault(p =>
                    p.Name.Equals(protoName, StringComparison.OrdinalIgnoreCase));

                // Если протокола нет, создаём.
                if (protocol is null)
                {
                    protocol = new Protocol { Name = protoName, Layer = 0 };
                    _db.Protocols.Add(protocol);
                    protocols.Add(protocol);
                }

                // Превращаем payload в байты.
                var payload = Encoding.UTF8.GetBytes(row.Payload);

                // Добавляем пакет.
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

            // Добавляем сессию.
            _db.Captures.Add(capture);

            // Добавляем пакеты.
            _db.Packets.AddRange(packets);

            // Сохраняем.
            _db.SaveChanges();

            // Запоминаем текущий фильтр.
            string currentFilter = SelectedProtocolFilter ?? "Все";

            // Обновляем список протоколов.
            LoadProtocolFilters();

            // Восстанавливаем фильтр, если он ещё существует.
            SelectedProtocolFilter = ProtocolFilters.Contains(currentFilter)
                ? currentFilter
                : "Все";

            // Перезагружаем пакеты.
            LoadFromDb();

            // Показываем статус.
            StatusText = $"Импортировано {packets.Count} пакетов из {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            // Показываем ошибку.
            StatusText = $"Ошибка импорта: {ex.Message}";
        }
    }

    // Команда удаления выбранных пакетов.
    // selected приходит из DataGrid.SelectedItems.
    [RelayCommand]
    private void DeleteSelected(IList? selected)
    {
        // Превращаем выбранные элементы в список Packet.
        var items = selected?.Cast<Packet>().ToList() ?? new List<Packet>();

        // Если ничего не выбрано.
        if (items.Count == 0)
        {
            // Показываем подсказку.
            StatusText = "Сначала выберите пакеты в таблице";
            return;
        }

        // Спрашиваем подтверждение.
        var result = MessageBox.Show(
            $"Удалить выбранные пакеты ({items.Count} шт.)?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        // Если пользователь отказался, выходим.
        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            // Удаляем пакеты.
            _db.Packets.RemoveRange(items);

            // Сохраняем.
            _db.SaveChanges();

            // Перезагружаем таблицу.
            LoadFromDb();

            // Показываем статус.
            StatusText = $"Удалено пакетов: {items.Count}";
        }
        catch (Exception ex)
        {
            // Показываем ошибку.
            StatusText = $"Ошибка удаления: {ex.Message}";
        }
    }

    // Команда сохранения изменений.
    [RelayCommand]
    private void Save()
    {
        try
        {
            // Сохраняем всё, что накопилось в контексте.
            _db.SaveChanges();

            // Показываем статус.
            StatusText = "Изменения сохранены в базе";
        }
        catch (Exception ex)
        {
            // Показываем ошибку.
            StatusText = $"Ошибка сохранения: {ex.Message}";
        }
    }

    // Команда экспорта в CSV.
    [RelayCommand]
    private void ExportCsv()
    {
        // Если таблица пустая, экспортировать нечего.
        if (Packets.Count == 0)
        {
            // Показываем статус.
            StatusText = "Нечего экспортировать: таблица пустая";
            return;
        }

        // Создаём диалог сохранения.
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт пакетов в CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"packets_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        // Если пользователь закрыл диалог, выходим.
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            // Создаём построитель текста.
            var sb = new StringBuilder();

            // Заголовок CSV.
            sb.AppendLine("Timestamp,SourceIp,SourcePort,DestIp,DestPort,Protocol,Length,Ttl,Flags,Payload");

            // Проходим по отфильтрованным пакетам.
            foreach (var p in Packets)
            {
                // Форматируем дату.
                string timestamp = p.Timestamp.ToString(
                    "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

                // Превращаем payload в текст.
                string payload = Encoding.UTF8.GetString(p.Payload);

                // Собираем строку CSV.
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

            // Записываем файл в UTF-8.
            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);

            // Показываем статус.
            StatusText = $"Экспортировано {Packets.Count} пакетов в {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            // Показываем ошибку.
            StatusText = $"Ошибка экспорта: {ex.Message}";
        }
    }

    // Экранирование CSV-поля.
    private static string Escape(string? value)
    {
        // Если значение пустое, возвращаем пустую строку.
        if (string.IsNullOrEmpty(value))
            return "";

        // Проверяем, нужны ли кавычки.
        bool needQuotes = value.Contains(',') ||
                          value.Contains('"') ||
                          value.Contains('\n') ||
                          value.Contains('\r');

        // Если кавычки не нужны, возвращаем как есть.
        if (!needQuotes)
            return value;

        // Заключаем в кавычки и удваиваем внутренние кавычки.
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    // Команда обновления.
    [RelayCommand]
    private void Refresh()
    {
        // Запоминаем текущий фильтр.
        string currentFilter = SelectedProtocolFilter ?? "Все";

        // Обновляем список протоколов.
        LoadProtocolFilters();

        // Восстанавливаем фильтр.
        SelectedProtocolFilter = ProtocolFilters.Contains(currentFilter)
            ? currentFilter
            : "Все";

        // Перезагружаем данные.
        LoadFromDb();

        // Показываем статус.
        StatusText = "Список пакетов обновлён";
    }
}