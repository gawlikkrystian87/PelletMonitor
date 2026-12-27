
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Presentation.Views;

public partial class MainView : UserControl
{
    private static FilePickerFileType BackupFileType => new(UiText.Current.DataBackup)
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"]
    };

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

    private async void ExportBackupClick(object? sender, RoutedEventArgs e)
    {
        await RunBackupFilePickerAsync(async (viewModel, storageProvider) =>
        {
            var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = UiText.Current.ExportBackup,
                SuggestedFileName = "pellet-monitor-backup.json",
                FileTypeChoices = [BackupFileType]
            });
            if (file is null)
            {
                return;
            }

            await using var stream = await file.OpenWriteAsync();
            await viewModel.ExportBackupAsync(stream);
        });
    }

    private async void ImportBackupClick(object? sender, RoutedEventArgs e)
    {
        await RunBackupFilePickerAsync(async (viewModel, storageProvider) =>
        {
            var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = UiText.Current.ImportBackup,
                AllowMultiple = false,
                FileTypeFilter = [BackupFileType]
            });
            if (files.Count == 0)
            {
                return;
            }

            await using var stream = await files[0].OpenReadAsync();
            await viewModel.ImportBackupAsync(stream);
        });
    }

    private async Task RunBackupFilePickerAsync(
        Func<MainViewModel, IStorageProvider, Task> action)
    {
        try
        {
            if (DataContext is not MainViewModel viewModel)
            {
                throw new InvalidOperationException("The main view model is not available.");
            }

            var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider
                ?? throw new InvalidOperationException("The platform file picker is not available.");
            await action(viewModel, storageProvider);
        }
        catch (Exception exception)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ReportExternalError(exception);
            }
            else
            {
                App.LogUnexpectedException(exception);
            }
        }
    }
}