using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Infrastructure;

namespace PelletMonitor.App.Android
{
    [Application]
    public class Application : AvaloniaAndroidApplication<Presentation.App>
    {
        protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        public override void OnCreate()
        {
            base.OnCreate();

            var directory = FilesDir?.AbsolutePath
                ?? ApplicationContext?.CacheDir?.AbsolutePath
                ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Directory.CreateDirectory(directory);
            var databasePath = Path.Combine(directory, "pellet-monitor.db");
            var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
                .UseSqlite($"Data Source={databasePath}")
                .Options;

            using var dbContext = new PelletMonitorDbContext(options);
            DatabaseInitializer.InitializeAsync(dbContext).GetAwaiter().GetResult();
        }

        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        {
            return base.CustomizeAppBuilder(builder)
            .WithInterFont();
        }
    }
}
