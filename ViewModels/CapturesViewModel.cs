using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using Курсовой_проект.Data;

namespace Курсовой_проект.ViewModels;

public record CaptureRow(
    int Id,
    string Name,
    DateTime CreatedAt,
    string Source,
    int PacketCount,
    string? Description);

public partial class CapturesViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();

    public ObservableCollection<CaptureRow> Captures { get; } = new();

    [ObservableProperty] private string statusText = "";
    [ObservableProperty] private string totalText = "";
    [ObservableProperty] private bool isEmpty;

    public CapturesViewModel()
    {
        Load();

        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&
            NavigationState.Instance.CurrentPage == AppPage.Captures)
        {
            Refresh();
        }
    }

    private void Load()
    {
        Captures.Clear();

        var rows = _db.Captures
            .Include(c => c.Packets)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CaptureRow(
                c.Id,
                c.Name,
                c.CreatedAt,
                c.Source,
                c.Packets.Count,
                c.Description))
            .ToList();

        foreach (var row in rows)
            Captures.Add(row);

        IsEmpty = rows.Count == 0;

        int packets = rows.Sum(r => r.PacketCount);
        TotalText = $"Сессий: {rows.Count}, пакетов: {packets}";
        StatusText = rows.Count == 0
            ? "Сессий пока нет. Сгенерируйте пакеты или импортируйте CSV."
            : "";
    }

    [RelayCommand]
    private void Refresh()
    {
        Load();
        StatusText = "Список сессий обновлён";
    }

    [RelayCommand]
    private void Delete(CaptureRow? row)
    {
        if (row is null)
        {
            StatusText = "Сначала выберите сессию в таблице";
            return;
        }

        var result = MessageBox.Show(
            $"Удалить сессию «{row.Name}» и все её пакеты ({row.PacketCount} шт.)?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            var capture = _db.Captures.FirstOrDefault(c => c.Id == row.Id);
            if (capture is null)
            {
                StatusText = "Сессия уже удалена";
                Load();
                return;
            }

            _db.Captures.Remove(capture);
            _db.SaveChanges();

            Load();
            StatusText = $"Сессия «{row.Name}» удалена";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка удаления: {ex.Message}";
        }
    }
}