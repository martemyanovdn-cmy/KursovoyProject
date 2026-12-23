using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Курсовой_проект.Data;

namespace Курсовой_проект.ViewModels;

public record ProtocolStatRow(string Name, int Count, double Percent);
public record IpStatRow(string Ip, int Count);

public partial class StatsViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();

    public ObservableCollection<ProtocolStatRow> Protocols { get; } = new();
    public ObservableCollection<IpStatRow> TopIps { get; } = new();

    [ObservableProperty] private string totalPackets = "0";
    [ObservableProperty] private string totalSessions = "0";
    [ObservableProperty] private string averageLength = "0 байт";
    [ObservableProperty] private string totalVolume = "0 КБ";
    [ObservableProperty] private string statusText = "";

    public StatsViewModel()
    {
        Load();

        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&
            NavigationState.Instance.CurrentPage == AppPage.Stats)
        {
            Refresh();
        }
    }

    [RelayCommand]
    private void Refresh()
    {
        Load();
        StatusText = "Статистика обновлена";
    }

    private void Load()
    {
        Protocols.Clear();
        TopIps.Clear();

        var packets = _db.Packets
            .Include(p => p.Protocol)
            .ToList();

        int sessions = _db.Captures.Count();

        TotalPackets = packets.Count.ToString();
        TotalSessions = sessions.ToString();

        if (packets.Count == 0)
        {
            AverageLength = "0 байт";
            TotalVolume = "0 КБ";
            StatusText = "В базе пока нет пакетов";
            return;
        }

        long bytes = packets.Sum(p => (long)p.Length);
        double avg = packets.Average(p => p.Length);

        AverageLength = $"{avg:F1} байт";
        TotalVolume = $"{bytes / 1024.0:F1} КБ";
        StatusText = "";

        foreach (var g in packets
                     .GroupBy(p => p.ProtocolName)
                     .OrderByDescending(g => g.Count()))
        {
            double percent = g.Count() * 100.0 / packets.Count;
            Protocols.Add(new ProtocolStatRow(g.Key, g.Count(), percent));
        }

        var topIps = packets
            .SelectMany(p => new[] { p.SourceIp, p.DestIp })
            .Where(ip => !string.IsNullOrWhiteSpace(ip))
            .GroupBy(ip => ip)
            .OrderByDescending(g => g.Count())
            .Take(5);

        foreach (var g in topIps)
            TopIps.Add(new IpStatRow(g.Key, g.Count()));
    }
}