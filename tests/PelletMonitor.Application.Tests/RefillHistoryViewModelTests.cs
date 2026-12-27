using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using PelletMonitor.Application;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class RefillHistoryViewModelTests
{
    [Fact]
    public async Task SelectingRefillOpensEditForm()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var season = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-7), 0, true);
            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-3), 2, 15);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();
            var refill = Assert.Single(viewModel.HistoryEntries, entry => entry.IsRegular);

            viewModel.SelectedHistoryEntry = refill;

            Assert.True(viewModel.EditRefillFormVisible);
            Assert.True(viewModel.SelectedEntryIsRegular);
            Assert.Equal(refill.Date, viewModel.EditRegularDate);
            Assert.Equal("2", viewModel.EditRegularBagCount);
            Assert.Equal("15", viewModel.EditRegularBagWeight);
            Assert.Equal(30, refill.TotalKg);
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

    [Fact]
    public async Task SelectingSeasonBoundaryEntryOpensItsRestrictedEditor()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
            var season = await service.CreateSeasonAsync(hopper.Id, startDate, 80, false);
            var endDate = startDate.AddDays(5);
            await service.CreateRegularEntryAsync(season.Id, endDate, 1, 15);
            await service.CloseSeasonAsync(season.Id);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            var startEntry = Assert.Single(viewModel.HistoryEntries, entry => entry.IsSeasonStart);
            viewModel.SelectedHistoryEntry = startEntry;

            Assert.True(viewModel.EditRefillFormVisible);
            Assert.True(viewModel.SelectedEntryIsSeasonStart);
            Assert.False(viewModel.SelectedEntryIsRegular);
            Assert.Equal(startEntry.Date, viewModel.EditSeasonStartDate);
            Assert.False(viewModel.EditSeasonIsFull);
            Assert.Equal("80", viewModel.EditSeasonInitialQuantity);
            viewModel.EditSeasonStartDate = startDate.AddDays(-1).ToString("yyyy-MM-dd");
            viewModel.EditSeasonInitialQuantity = "75";
            await viewModel.SaveSeasonStartCommand.ExecuteAsync(null);

            var updatedSeason = Assert.Single(viewModel.Seasons);
            Assert.Equal(startDate.AddDays(-1), updatedSeason.StartDate);
            Assert.Equal(
                75,
                Assert.Single(updatedSeason.Entries, entry => entry.Type == PelletMonitor.Domain.RefillEntryType.SeasonStart)
                    .InitialQuantityKg);

            var endEntry = Assert.Single(viewModel.HistoryEntries, entry => entry.IsSeasonEnd);
            viewModel.SelectedHistoryEntry = endEntry;

            Assert.True(viewModel.EditRefillFormVisible);
            Assert.True(viewModel.SelectedEntryIsSeasonEnd);
            Assert.False(viewModel.SelectedEntryIsRegular);
            Assert.Equal(endEntry.Date, viewModel.EditSeasonEndDate);
            Assert.Equal("1", viewModel.EditSeasonEndBagCount);
            Assert.Equal("15", viewModel.EditSeasonEndBagWeight);
            var updatedEndDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
            viewModel.EditSeasonEndDate = updatedEndDate.ToString("yyyy-MM-dd");
            viewModel.EditSeasonEndBagCount = "2";
            viewModel.EditSeasonEndBagWeight = "20";
            await viewModel.SaveSeasonEndDateCommand.ExecuteAsync(null);

            var updatedSeasonEndSeason = Assert.Single(viewModel.Seasons);
            Assert.Equal((DateOnly?)updatedEndDate, updatedSeasonEndSeason.EndDate);
            var updatedSeasonEnd = Assert.Single(
                updatedSeasonEndSeason.Entries,
                entry => entry.Type == PelletMonitor.Domain.RefillEntryType.SeasonEnd);
            Assert.Equal(2, updatedSeasonEnd.BagCount);
            Assert.Equal(20, updatedSeasonEnd.BagWeightKg);
            Assert.Equal(40, updatedSeasonEnd.TotalKg);

            viewModel.SelectedHistoryEntry = Assert.Single(
                viewModel.HistoryEntries,
                entry => entry.IsSeasonEnd);
            Assert.True(viewModel.CanConvertSeasonEndToRegular);
            await viewModel.ChangeSeasonEndToRegularCommand.ExecuteAsync(null);

            var reopenedSeason = Assert.Single(viewModel.Seasons);
            Assert.True(reopenedSeason.IsActive);
            var convertedEntry = Assert.Single(
                reopenedSeason.Entries,
                entry => entry.Type == PelletMonitor.Domain.RefillEntryType.Regular);
            Assert.Equal(updatedEndDate, convertedEntry.Date);
            Assert.Equal(2, convertedEntry.BagCount);
            Assert.Equal(20, convertedEntry.BagWeightKg);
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

    [Fact]
    public async Task SelectedSeasonShowsConsumptionRefillCountAndDailyAverageAndCanBeClosed()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var season = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-10), 0, true);
            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-6), 2, 15);
            await service.CreateRegularEntryAsync(season.Id, today.AddDays(-2), 1, 20);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.Equal("50", viewModel.SelectedSeasonTotalConsumption);
            Assert.Equal("2", viewModel.SelectedSeasonRefillCount);
            Assert.Equal(NumericTextFormatter.Format(5m), viewModel.SelectedSeasonAverageDailyConsumption);
            Assert.True(viewModel.CanCloseSelectedSeason);

            await viewModel.CloseSeasonCommand.ExecuteAsync(null);

            Assert.True(viewModel.SelectedSeasonClosed);
            Assert.False(viewModel.CanCloseSelectedSeason);
            Assert.Equal("50", viewModel.SelectedSeasonTotalConsumption);
            Assert.Equal("2", viewModel.SelectedSeasonRefillCount);
            Assert.Equal(NumericTextFormatter.Format(6.25m), viewModel.SelectedSeasonAverageDailyConsumption);
            Assert.Contains(viewModel.SelectedEntries, entry => entry.Type == UiText.Current.SeasonEnd);
            Assert.DoesNotContain(viewModel.SelectedEntries, entry => entry.Type == UiText.Current.Regular &&
                entry.Date == today.AddDays(-2).ToString("yyyy-MM-dd"));
            Assert.False(viewModel.SelectedSeasonActive);
            viewModel.ShowAddRefillFormCommand.Execute(null);
            Assert.False(viewModel.AddRefillFormVisible);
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

    [Fact]
    public async Task NewSeasonButtonIsEnabledOnlyAfterTheActiveSeasonIsClosed()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var activeSeason = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-10), 0, true);
            await service.CreateRegularEntryAsync(activeSeason.Id, today.AddDays(-2), 1, 15);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.False(viewModel.CanCreateSeason);
            viewModel.ShowNewSeasonFormCommand.Execute(null);
            Assert.False(viewModel.NewSeasonFormVisible);

            await service.CloseSeasonAsync(activeSeason.Id);
            await viewModel.InitializeAsync();

            Assert.True(viewModel.CanCreateSeason);
            viewModel.ShowNewSeasonFormCommand.Execute(null);
            Assert.True(viewModel.NewSeasonFormVisible);
            await viewModel.CreateSeasonCommand.ExecuteAsync(null);

            Assert.False(viewModel.NewSeasonFormVisible);
            Assert.False(viewModel.CanCreateSeason);
            Assert.True(viewModel.SelectedSeasonActive);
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

    [Fact]
    public async Task SelectingSeasonFiltersHistoryAndShowsNewestSeasonFirstInNavigation()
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
            await service.CloseSeasonAsync(firstSeason.Id);
            var secondSeason = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-9), 0, true);
            var latestEntry = await service.CreateRegularEntryAsync(secondSeason.Id, today.AddDays(-3), 2, 20);
            var viewModel = new MainViewModel(service);

            await viewModel.InitializeAsync();

            Assert.Equal(
                new[] { secondSeason.Id, firstSeason.Id },
                viewModel.SeasonNavigationItems.Select(season => season.Id));
            Assert.Equal(2, viewModel.HistoryEntries.Count);
            Assert.Equal(latestEntry.Id, viewModel.HistoryEntries[0].EntryId);
            Assert.All(viewModel.HistoryEntries, entry => Assert.True(entry.Date.CompareTo(viewModel.HistoryEntries[0].Date) <= 0));

            viewModel.SelectedSeason = viewModel.Seasons.Single(season => season.Id == firstSeason.Id);

            Assert.Equal(2, viewModel.HistoryEntries.Count);
            Assert.All(viewModel.HistoryEntries, entry => Assert.Equal(firstSeason.Id, entry.SeasonId));
            Assert.Equal(today.AddDays(-15).ToString("yyyy-MM-dd"), viewModel.HistoryEntries[0].Date);
            Assert.Equal(firstSeason.Name, viewModel.DashboardSeasonName);
            Assert.Equal(viewModel.Seasons.Single(season => season.Id == firstSeason.Id).EndDate?.ToString("yyyy-MM-dd"), viewModel.DashboardLastRefillDate);
            Assert.Equal(UiText.Current.NotApplicable, viewModel.DashboardHopperStateValue);

            viewModel.SelectedSeason = viewModel.Seasons.Single(season => season.Id == secondSeason.Id);

            Assert.Equal(secondSeason.Name, viewModel.DashboardSeasonName);
            Assert.Equal(latestEntry.Date.ToString("yyyy-MM-dd"), viewModel.DashboardLastRefillDate);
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
