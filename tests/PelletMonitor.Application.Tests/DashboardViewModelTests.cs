using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class DashboardViewModelTests
{
    [Fact]
    public async Task DashboardRecalculatesRefillValuesAndShowsNoActiveSeasonAfterClosure()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var startDate = today.AddDays(-7);
            var refillDate = today.AddDays(-2);
            var season = await service.CreateSeasonAsync(hopper.Id, startDate, 80, false);
            var refill = await service.CreateRegularEntryAsync(season.Id, refillDate, 1, 15);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.True(viewModel.ActiveSeasonDashboardVisible);
            Assert.False(viewModel.NoActiveSeasonVisible);
            Assert.Equal(season.Name, viewModel.DashboardSeasonName);
            Assert.Equal("15", viewModel.DashboardTotalConsumption);
            Assert.True(viewModel.DashboardAverageDailyConsumptionVisible);
            Assert.Equal("2.14", viewModel.DashboardAverageDailyConsumption);
            Assert.Equal(refillDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), viewModel.DashboardLastRefillDate);
            Assert.True(viewModel.DashboardHopperStateVisible);
            Assert.Equal(NumericTextFormatter.Format(500m - 15m / 7m * 2), viewModel.DashboardHopperStateValue);
            Assert.True(viewModel.DashboardHopperStateProgressVisible);

            await service.ChangeRegularEntryAsync(refill.Id, refillDate, 2, 20);
            await viewModel.InitializeAsync();

            Assert.Equal("40", viewModel.DashboardTotalConsumption);
            Assert.Equal("5.71", viewModel.DashboardAverageDailyConsumption);
            Assert.Equal(NumericTextFormatter.Format(500m - 40m / 7m * 2), viewModel.DashboardHopperStateValue);

            await service.CloseSeasonAsync(season.Id);
            await viewModel.InitializeAsync();

            Assert.False(viewModel.ActiveSeasonDashboardVisible);
            Assert.True(viewModel.NoActiveSeasonVisible);
            Assert.Equal(season.Name, viewModel.DashboardSeasonName);
            Assert.Equal(
                viewModel.Seasons.Single(value => value.Id == season.Id).EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                viewModel.DashboardLastRefillDate);
            Assert.True(viewModel.DashboardHopperStateVisible);
            Assert.Equal(UiText.Current.NotApplicable, viewModel.DashboardHopperStateValue);
            Assert.False(viewModel.DashboardHopperStateProgressVisible);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [Fact]
    public async Task DashboardShowsNoEstimateWithoutConsumptionDataAndClampsEstimatedStock()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var season = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-10), 0, true);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.True(viewModel.DashboardHopperStateVisible);
            Assert.Equal(UiText.Current.InsufficientData, viewModel.DashboardHopperStateValue);
            Assert.False(viewModel.DashboardHopperStateProgressVisible);

            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-1), 100, 100);
            await viewModel.InitializeAsync();

            Assert.Equal("0", viewModel.DashboardHopperStateValue);
            Assert.Equal(0, viewModel.DashboardHopperStateProgress);
            Assert.True(viewModel.DashboardHopperStateProgressVisible);
        }
        finally
        {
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
