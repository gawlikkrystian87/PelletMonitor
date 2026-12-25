
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Presentation.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }
}