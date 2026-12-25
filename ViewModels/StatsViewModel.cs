using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Курсовой_проект.Data;

namespace Курсовой_проект.ViewModels;

// Строка статистики по протоколу.
public record ProtocolStatRow(string Name, int Count, double Percent);

// Строка топ-IP.
public record IpStatRow(string Ip, int Count);

// ViewModel экрана статистики.
public partial class StatsViewModel : ObservableObject
{
    // Контекст базы на время жизни экрана.
    private readonly AppDbContext _db = new();

    // Список протоколов для отображения.
    public ObservableCollection<ProtocolStatRow> Protocols { get; } = new();

    // Список топ-5 IP.
    public ObservableCollection<IpStatRow> TopIps { get; } = new();

    // Всего пакетов. Строка, потому что в XAML удобно показывать текст.
    [ObservableProperty] private string totalPackets = "0";

    // Всего сессий.
    [ObservableProperty] private string totalSessions = "0";

    // Средняя длина пакета.
    [ObservableProperty] private string averageLength = "0 байт";

    // Общий объём трафика.
    [ObservableProperty] private string totalVolume = "0 КБ";

    // Статусная строка.
    [ObservableProperty] private string statusText = "";

    // Конструктор.
    public StatsViewModel()
    {
        // Считаем статистику при создании экрана.
        Load();

        // Подписываемся на смену страницы.
        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    // Обработчик навигации.
    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Если изменилась CurrentPage.
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&

            // И пользователь пришёл на статистику.
            NavigationState.Instance.CurrentPage == AppPage.Stats)
        {
            // Пересчитываем статистику.
            Refresh();
        }
    }

    // Команда обновления.
    [RelayCommand]
    private void Refresh()
    {
        // Пересчитываем.
        Load();

        // Показываем статус.
        StatusText = "Статистика обновлена";
    }

    // Метод расчёта статистики.
    private void Load()
    {
        // Очищаем списки.
        Protocols.Clear();
        TopIps.Clear();

        // Загружаем пакеты вместе с протоколами.
        var packets = _db.Packets
            .Include(p => p.Protocol)
            .ToList();

        // Считаем количество сессий.
        int sessions = _db.Captures.Count();

        // Записываем количество пакетов.
        TotalPackets = packets.Count.ToString();

        // Записываем количество сессий.
        TotalSessions = sessions.ToString();

        // Если пакетов нет.
        if (packets.Count == 0)
        {
            // Средняя длина — ноль.
            AverageLength = "0 байт";

            // Объём — ноль.
            TotalVolume = "0 КБ";

            // Показываем статус.
            StatusText = "В базе пока нет пакетов";
            return;
        }

        // Считаем общий объём в байтах.
        long bytes = packets.Sum(p => (long)p.Length);

        // Считаем среднюю длину.
        double avg = packets.Average(p => p.Length);

        // Форматируем среднюю длину.
        AverageLength = $"{avg:F1} байт";

        // Переводим байты в килобайты.
        TotalVolume = $"{bytes / 1024.0:F1} КБ";

        // Очищаем статус.
        StatusText = "";

        // Группируем пакеты по протоколам.
        foreach (var g in packets
                     .GroupBy(p => p.ProtocolName)
                     .OrderByDescending(g => g.Count()))
        {
            // Считаем процент.
            double percent = g.Count() * 100.0 / packets.Count;

            // Добавляем строку.
            Protocols.Add(new ProtocolStatRow(g.Key, g.Count(), percent));
        }

        // Собираем топ-5 IP.
        var topIps = packets

            // Берём IP источника и IP назначения.
            .SelectMany(p => new[] { p.SourceIp, p.DestIp })

            // Убираем пустые.
            .Where(ip => !string.IsNullOrWhiteSpace(ip))

            // Группируем по IP.
            .GroupBy(ip => ip)

            // Сортируем по количеству.
            .OrderByDescending(g => g.Count())

            // Берём 5.
            .Take(5);

        // Добавляем топ в коллекцию.
        foreach (var g in topIps)
            TopIps.Add(new IpStatRow(g.Key, g.Count()));
    }
}