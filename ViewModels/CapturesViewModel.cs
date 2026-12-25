using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using Курсовой_проект.Data;

namespace Курсовой_проект.ViewModels;

// Запись одной строки таблицы сессий.
public record CaptureRow(
    int Id,
    string Name,
    DateTime CreatedAt,
    string Source,
    int PacketCount,
    string? Description);

// ViewModel экрана сессий.
public partial class CapturesViewModel : ObservableObject
{
    // Запись одной строки таблицы сессий.
    private readonly AppDbContext _db = new();

    // Коллекция строк для таблицы.
    public ObservableCollection<CaptureRow> Captures { get; } = new();

    // Статусная строка.
    [ObservableProperty] private string statusText = "";
    // Итоговая строка: сколько сессий и пакетов.
    [ObservableProperty] private string totalText = "";
    // Флаг пустого списка.
    [ObservableProperty] private bool isEmpty;

    public CapturesViewModel()
    {
        // Загружаем сессии при создании экрана.
        Load();

        // Загружаем сессии при создании экрана.
        NavigationState.Instance.PropertyChanged += OnNavigationChanged;
    }

    // Обработчик навигации.
    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Если изменилось именно CurrentPage И новая страница — это экран сессий.
        if (e.PropertyName == nameof(NavigationState.CurrentPage) &&
            NavigationState.Instance.CurrentPage == AppPage.Captures)
        {
            // Обновляем список.
            Refresh();
        }
    }

    // Метод загрузки данных.
    private void Load()
    {
        // Очищаем таблицу.
        Captures.Clear();

        // Загружаем сессии из базы.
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

        // Добавляем строки в коллекцию.
        foreach (var row in rows)
            Captures.Add(row);

        // Если строк нет, включаем пустое состояние.
        IsEmpty = rows.Count == 0;

        // Считаем общее количество пакетов.
        int packets = rows.Sum(r => r.PacketCount);

        // Формируем итоговую строку.
        TotalText = $"Сессий: {rows.Count}, пакетов: {packets}";

        // Формируем статус.
        StatusText = rows.Count == 0
            ? "Сессий пока нет. Сгенерируйте пакеты или импортируйте CSV."
            : "";
    }

    // Команда обновления списка.
    [RelayCommand]
    private void Refresh()
    {
        // Перезагружаем данные.
        Load();
        StatusText = "Список сессий обновлён";
    }

    // Команда удаления сессии.
    // Параметр row приходит из кнопки в строке таблицы.
    [RelayCommand]
    private void Delete(CaptureRow? row)
    {
        // Если строка не выбрана.
        if (row is null)
        {
            StatusText = "Сначала выберите сессию в таблице";
            return;
        }

        // Спрашиваем подтверждение.
        var result = MessageBox.Show(
            $"Удалить сессию «{row.Name}» и все её пакеты ({row.PacketCount} шт.)?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        // Если пользователь нажал «Нет», выходим.
        if (result != MessageBoxResult.Yes)
            return;

        // Ловим ошибки базы.
        try
        {
            // Ищем сессию по Id.
            var capture = _db.Captures.FirstOrDefault(c => c.Id == row.Id);

            // Если сессия уже удалена.
            if (capture is null)
            {
                StatusText = "Сессия уже удалена";
                Load();
                return;
            }

            // Удаляем сессию.
            _db.Captures.Remove(capture);

            // Сохраняем изменения.
            _db.SaveChanges();

            // Обновляем список.
            Load();
            StatusText = $"Сессия «{row.Name}» удалена";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка удаления: {ex.Message}";
        }
    }
}