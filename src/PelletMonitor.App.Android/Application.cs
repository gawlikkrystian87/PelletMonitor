using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.App.Android
{
    [Application]
    public class Application : AvaloniaAndroidApplication<Presentation.App>
    {
        private PelletMonitorDbContext? _dbContext;

        protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        public override void OnCreate()
        {
            base.OnCreate();
            Presentation.App.UnexpectedExceptionLogger = exception =>
                Android.Util.Log.Error("PelletMonitor", exception.ToString());

            var directory = FilesDir?.AbsolutePath
                ?? ApplicationContext?.CacheDir?.AbsolutePath
                ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Directory.CreateDirectory(directory);
            var databasePath = Path.Combine(directory, "pellet-monitor.db");
            var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
                .UseSqlite($"Data Source={databasePath}")
                .Options;

            _dbContext = new PelletMonitorDbContext(options);
            DatabaseInitializer.InitializeAsync(_dbContext).GetAwaiter().GetResult();
            Presentation.App.MainViewModelFactory = () =>
            {
                var dbContext = _dbContext
                    ?? throw new InvalidOperationException("The database is not initialized.");
                return new MainViewModel(
                    new SeasonManagementService(new UnitOfWork(dbContext)),
                    new BackupService(dbContext));
            };
        }

        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        {
            return base.CustomizeAppBuilder(builder)
            .WithInterFont();
        }

        public override void OnTerminate()
        {
            _dbContext?.Dispose();
            _dbContext = null;
            base.OnTerminate();
        }
    }
}
