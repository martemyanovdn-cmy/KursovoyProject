using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace Курсовой_проект.ViewModels;

// Перечисление страниц приложения.
public enum AppPage { Packets, Captures, Stats }

public partial class MainViewModel : ObservableObject
{
    // Текущая страница. По умолчанию — пакеты.
    [ObservableProperty]
    private AppPage currentPage = AppPage.Packets;

    public MainViewModel()
    {

    }

    // Команда переключения страницы.
    // Параметр page приходит из кнопки меню.
    [RelayCommand]
    private void Show(AppPage page)
    {
        // Меняем текущую страницу.
        CurrentPage = page;

        // Сообщаем NavigationState, что страница изменилась.
        NavigationState.Instance.CurrentPage = page;
    }
}