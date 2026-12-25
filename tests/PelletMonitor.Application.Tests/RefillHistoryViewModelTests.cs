using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class RefillHistoryViewModelTests
{
    [Fact]
    public async Task HistoryFiltersBySeasonAndKeepsNewestEntriesFirst()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var firstSeasonStart = today.AddDays(-20);
            var firstSeason = await service.CreateSeasonAsync(hopper.Id, firstSeasonStart, 0, true);
            await service.CreateRegularEntryAsync(firstSeason.Id, today.AddDays(-15), 1, 15);
            await service.CloseSeasonAsync(firstSeason.Id, today.AddDays(-10), 1, 15);
            var secondSeason = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-9), 0, true);
            var latestEntry = await service.CreateRegularEntryAsync(secondSeason.Id, today.AddDays(-3), 2, 20);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.Equal(5, viewModel.HistoryEntries.Count);
            Assert.Equal(latestEntry.Id, viewModel.HistoryEntries[0].EntryId);
            Assert.All(viewModel.HistoryEntries, entry => Assert.True(entry.Date.CompareTo(viewModel.HistoryEntries[0].Date) <= 0));

            viewModel.SelectedHistorySeason = viewModel.HistorySeasonOptions.Single(
                option => option.SeasonId == firstSeason.Id);

            Assert.Equal(3, viewModel.HistoryEntries.Count);
            Assert.All(viewModel.HistoryEntries, entry => Assert.Equal(firstSeason.Id, entry.SeasonId));
            Assert.Equal(today.AddDays(-10).ToString("yyyy-MM-dd"), viewModel.HistoryEntries[0].Date);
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
