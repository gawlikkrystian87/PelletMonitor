using System;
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

        try
        {
            using var host = CreateHost(args);
            host.Start();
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
        builder.Services.AddDbContext<PelletMonitorDbContext>(options =>
            options.UseSqlite("Data Source=pellet-monitor.db"));
        builder.Services.AddScoped<IUnitOfWork>(provider =>
            provider.GetRequiredService<PelletMonitorDbContext>());
        return builder.Build();
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<Presentation.App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
