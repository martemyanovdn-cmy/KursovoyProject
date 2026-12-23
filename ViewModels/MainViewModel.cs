using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Курсовой_проект.Messages;

namespace Курсовой_проект.ViewModels;

public enum AppPage { Packets, Captures, Stats }

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private AppPage currentPage = AppPage.Packets;

    public MainViewModel()
    {
        WeakReferenceMessenger.Default.Register<CaptureSelectedMessage>(
            this, (recipient, message) => CurrentPage = AppPage.Packets);
    }

    [RelayCommand]
    private void Show(AppPage page)
    {
        CurrentPage = page;
        NavigationState.Instance.CurrentPage = page;
    }
}