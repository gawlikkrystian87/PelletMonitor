using System;
using System.IO;
using Avalonia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using Serilog;

namespace PelletMonitor.App;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File("logs/pellet-monitor-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();
        Presentation.App.UnexpectedExceptionLogger =
            exception => Log.Error(exception, "Unexpected presentation operation failed");

        try
        {
            using var host = CreateHost(args);
            host.Start();
            using var scope = host.Services.CreateScope();
            Presentation.App.MainViewModelFactory = () =>
                new Presentation.ViewModels.MainViewModel(
                    scope.ServiceProvider.GetRequiredService<ISeasonManagementService>(),
                    scope.ServiceProvider.GetRequiredService<IBackupService>());
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (BusinessRuleException exception)
        {
            Log.Warning(exception, "Business operation failed");
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IHost CreateHost(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PelletMonitor");
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, "pellet-monitor.db");

        builder.Services.AddDbContext<PelletMonitorDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));
        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
        builder.Services.AddScoped<ISeasonManagementService, SeasonManagementService>();
        builder.Services.AddScoped<IBackupService, BackupService>();
        var host = builder.Build();

        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PelletMonitorDbContext>();
        DatabaseInitializer.InitializeAsync(dbContext).GetAwaiter().GetResult();

        return host;
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<Presentation.App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
