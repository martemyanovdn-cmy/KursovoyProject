using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Курсовой_проект.ViewModels;

// sealed означает, что от класса нельзя наследоваться.
public sealed class NavigationState : INotifyPropertyChanged
{

    // Через NavigationState.Instance все ViewModel видят одно состояние.
    public static NavigationState Instance { get; } = new();

    // Текущая страница. По умолчанию первое значение enum — Packets.
    private AppPage _currentPage;

    // Публичное свойство текущей страницы.
    public AppPage CurrentPage
    {
        get => _currentPage;
        set
        {
            // Если страница не изменилась, выходим.
            if (_currentPage == value)
                return;

            // Сохраняем новое значение.
            _currentPage = value;

            // Сообщаем подписчикам, что CurrentPage изменилось.
            OnPropertyChanged();
        }
    }

    // Событие изменения свойств.
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        // Если есть подписчики, сообщаем им имя изменившегося свойства.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}