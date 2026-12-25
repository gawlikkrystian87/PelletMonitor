using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PelletMonitor.Presentation.ViewModels;
using PelletMonitor.Presentation.Views;

namespace PelletMonitor.Presentation;

public partial class App : Avalonia.Application
{
    public static Func<MainViewModel>? MainViewModelFactory { get; set; }

    public static Action<Exception> UnexpectedExceptionLogger { get; set; } =
        exception => Trace.TraceError(exception.ToString());

    public static void LogUnexpectedException(Exception exception)
    {
        UnexpectedExceptionLogger(exception);
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        this.AttachDeveloperTools();
#endif
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = CreateMainViewModel()
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory =
                () => new MainView { DataContext = CreateMainViewModel() };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = CreateMainViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainViewModel CreateMainViewModel()
    {
        return MainViewModelFactory?.Invoke()
            ?? throw new InvalidOperationException("The season management service has not been configured.");
    }
}