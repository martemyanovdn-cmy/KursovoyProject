using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Курсовой_проект.ViewModels;

public sealed class NavigationState : INotifyPropertyChanged
{
    public static NavigationState Instance { get; } = new();

    private AppPage _currentPage;

    public AppPage CurrentPage
    {
        get => _currentPage;
        set
        {
            if (_currentPage == value)
                return;

            _currentPage = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}