using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class StatisticsViewModelTests
{
    [Fact]
    public async Task StatisticsCompareSeasonsAndCalculateInclusiveRangeConsumption()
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
            var startDate = today.AddDays(-5);
            var season = await service.CreateSeasonAsync(hopper.Id, startDate, 80, false);
            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-3), 2, 15);
            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-1), 1, 15);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            var seasonStatistics = Assert.Single(viewModel.SeasonStatistics);
            Assert.Equal("45", seasonStatistics.TotalConsumptionKg);
            Assert.Equal("9", seasonStatistics.AverageDailyConsumptionKg);

            viewModel.StatisticsRangeStart = today.AddDays(-3).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            viewModel.StatisticsRangeEnd = today.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            viewModel.CalculateStatisticsRangeCommand.Execute(null);

            Assert.True(viewModel.StatisticsRangeResultVisible);
            Assert.Equal("22.5", viewModel.StatisticsRangeConsumption);

            viewModel.StatisticsRangeEnd = today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            viewModel.CalculateStatisticsRangeCommand.Execute(null);

            Assert.False(viewModel.StatisticsRangeResultVisible);
            Assert.NotEmpty(viewModel.ErrorMessage);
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
    public async Task SeasonWithoutElapsedDaysClearlyReportsUnavailableAverage()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            await service.CreateSeasonAsync(
                hopper.Id,
                DateOnly.FromDateTime(DateTime.UtcNow),
                0,
                isHopperFull: true);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            var statistics = Assert.Single(viewModel.SeasonStatistics);
            Assert.Equal("0", statistics.TotalConsumptionKg);
            Assert.Equal(UiText.Current.InsufficientData, statistics.AverageDailyConsumptionKg);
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
