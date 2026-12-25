using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

[CollectionDefinition("Settings UI", DisableParallelization = true)]
public sealed class SettingsUiTestCollection
{
}

[Collection("Settings UI")]
public sealed class SettingsManagementTests
{
    [Fact]
    public async Task SettingsArePersistedAppliedAndDoNotRewriteHistoricalEntries()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");
        var originalLanguage = UiText.Current.LanguageCode;

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var season = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-10), 0, true);
            var historical = await service.CreateRegularEntryAsync(
                season.Id,
                today.AddDays(-6),
                2);
            var viewModel = new MainViewModel(service);
            await viewModel.InitializeAsync();

            viewModel.DefaultBagWeight = "20";
            viewModel.HopperCapacitySetting = "300";
            viewModel.SelectedLanguage = viewModel.LanguageOptions.Single(option => option.Value == "en");
            viewModel.SelectedTheme = viewModel.ThemeOptions.Single(option => option.Value == "Dark");
            await viewModel.SaveSettingsCommand.ExecuteAsync(null);

            Assert.True(string.IsNullOrEmpty(viewModel.ErrorMessage), viewModel.ErrorMessage);
            Assert.Equal("en", (await service.GetSettingsAsync()).Language);
            Assert.Equal("en", UiText.Current.LanguageCode);
            Assert.Equal("Dashboard", UiText.Current.Dashboard);

            dbContext.ChangeTracker.Clear();
            var settings = await service.GetSettingsAsync();
            var updatedHopper = Assert.Single(await service.GetHoppersAsync());
            var storedHistorical = await new UnitOfWork(dbContext).RefillEntries.GetByIdAsync(historical.Id);
            var newEntry = await service.CreateRegularEntryAsync(
                season.Id,
                today.AddDays(-2),
                40);

            Assert.Equal(20, settings.DefaultBagWeightKg);
            Assert.Equal(300, settings.HopperCapacityKg);
            Assert.Equal("en", settings.Language);
            Assert.Equal("Dark", settings.Theme);
            Assert.Equal(300, updatedHopper.CapacityKg);
            Assert.NotNull(storedHistorical);
            Assert.Equal(15, storedHistorical.BagWeightKg);
            Assert.Equal(30, storedHistorical.TotalKg);
            Assert.Equal(20, newEntry.BagWeightKg);
            Assert.Equal(800, newEntry.TotalKg);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UpdateSettingsAsync(30, 400, "unsupported", "Light"));
            dbContext.ChangeTracker.Clear();
            var unchangedSettings = await service.GetSettingsAsync();
            var unchangedHopper = Assert.Single(await service.GetHoppersAsync());
            Assert.Equal(20, unchangedSettings.DefaultBagWeightKg);
            Assert.Equal(300, unchangedSettings.HopperCapacityKg);
            Assert.Equal("en", unchangedSettings.Language);
            Assert.Equal("Dark", unchangedSettings.Theme);
            Assert.Equal(300, unchangedHopper.CapacityKg);
        }
        finally
        {
            UiText.Current.ChangeLanguage(originalLanguage);
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    private static async Task<PelletMonitorDbContext> CreateContextAsync(string databasePath)
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        var dbContext = new PelletMonitorDbContext(options);
        await DatabaseInitializer.InitializeAsync(dbContext);
        return dbContext;
    }
}
