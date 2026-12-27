using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using PelletMonitor.Application;
using PelletMonitor.Domain;
using PelletMonitor.Infrastructure;

namespace PelletMonitor.Application.Tests;

public sealed class SeasonManagementServiceTests
{
    [Fact]
    public async Task CreateSeasonAddsStartAndBlocksAnotherOpenSeason()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var startDate = Today().AddDays(-20);

            var season = await service.CreateSeasonAsync(hopper.Id, startDate, 0, true);

            Assert.Equal(Season.CreateName(startDate), season.Name);
            Assert.True(Assert.Single(season.Entries).IsHopperFull);
            var storedSeason = Assert.Single(await service.GetSeasonsAsync(hopper.Id));
            Assert.True(Assert.Single(storedSeason.Entries).IsHopperFull);
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateSeasonAsync(hopper.Id, Today().AddDays(1), 0, true));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateSeasonAsync(hopper.Id, startDate.AddDays(1), 0, true));

            var refill = await service.CreateRegularEntryAsync(season.Id, startDate.AddDays(5), 1, 15);
            await service.CloseSeasonAsync(season.Id);
            var closedSeason = Assert.Single(await service.GetSeasonsAsync(hopper.Id));
            var seasonEnd = Assert.Single(closedSeason.Entries, entry => entry.Type == RefillEntryType.SeasonEnd);
            Assert.Equal(refill.Id, seasonEnd.Id);
            Assert.Equal(refill.Date, closedSeason.EndDate);

            var endDate = refill.Date;
            var nextSeason = await service.CreateSeasonAsync(hopper.Id, endDate.AddDays(1), 0, false);
            Assert.False(Assert.Single(nextSeason.Entries).IsHopperFull);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task ClosingSeasonWithoutRegularRefillsIsRejected()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var season = await service.CreateSeasonAsync(hopper.Id, Today().AddDays(-5), 0, true);

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CloseSeasonAsync(season.Id));

            var unchangedSeason = Assert.Single(await service.GetSeasonsAsync(hopper.Id));
            Assert.True(unchangedSeason.IsActive);
            Assert.Single(unchangedSeason.Entries);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task SeasonDateChangesPreserveEntryOrderAndRejectInvalidDates()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var unitOfWork = new UnitOfWork(dbContext);
            var service = new SeasonManagementService(unitOfWork);
            var hopper = await service.CreateHopperAsync("Main", 500);
            var startDate = Today().AddDays(-30);
            var regularDate = Today().AddDays(-20);
            var endDate = Today().AddDays(-10);
            var season = await service.CreateSeasonAsync(hopper.Id, startDate, 0, true);

            var regular = RefillEntry.Regular(Guid.NewGuid(), season.Id, regularDate, 2, 15);
            await unitOfWork.RefillEntries.AddAsync(regular);
            await unitOfWork.SaveChangesAsync();
            await service.CloseSeasonAsync(season.Id);

            await service.ChangeSeasonStartAsync(season.Id, startDate.AddDays(-1), 75, false);
            await service.ChangeSeasonEndAsync(season.Id, endDate.AddDays(1), 3, 20);

            var updated = await unitOfWork.Seasons.GetByIdAsync(season.Id);
            Assert.NotNull(updated);
            Assert.Equal(startDate.AddDays(-1), updated.StartDate);
            Assert.Equal(75, updated.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart).InitialQuantityKg);
            Assert.Equal(endDate.AddDays(1), updated.EndDate);
            var updatedEnd = Assert.Single(updated.Entries, entry => entry.Type == RefillEntryType.SeasonEnd);
            Assert.Equal(3, updatedEnd.BagCount);
            Assert.Equal(20, updatedEnd.BagWeightKg);
            Assert.Equal(60, updatedEnd.TotalKg);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeSeasonStartAsync(season.Id, endDate.AddDays(1), 0, false));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeSeasonEndAsync(season.Id, startDate.AddDays(-1), 1, 15));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeSeasonEndAsync(season.Id, endDate.AddDays(2), 0, 15));
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task SeasonEndCanBecomeRegularOnlyWhenNoLaterDatedEntryExists()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var today = Today();
            var firstSeason = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-30), 0, true);
            await service.CreateRegularEntryAsync(firstSeason.Id, today.AddDays(-25), 1, 15);
            await service.CloseSeasonAsync(firstSeason.Id);
            var latestSeason = await service.CreateSeasonAsync(hopper.Id, today.AddDays(-15), 0, true);
            var latestRegular = await service.CreateRegularEntryAsync(
                latestSeason.Id,
                today.AddDays(-10),
                2,
                20);
            await service.CloseSeasonAsync(latestSeason.Id);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeSeasonEndToRegularAsync(
                    firstSeason.Id,
                    today.AddDays(-20),
                    2,
                    15));

            await service.ChangeSeasonEndToRegularAsync(
                latestSeason.Id,
                latestRegular.Date,
                3,
                20);

            var updated = await service.GetSeasonsAsync(hopper.Id);
            Assert.True(Assert.Single(updated, season => season.Id == latestSeason.Id).IsActive);
            var converted = Assert.Single(
                Assert.Single(updated, season => season.Id == latestSeason.Id).Entries,
                entry => entry.Type == RefillEntryType.Regular && entry.Date == latestRegular.Date);
            Assert.Equal(3, converted.BagCount);
            Assert.Equal(20, converted.BagWeightKg);
            Assert.Equal(60, converted.TotalKg);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task DeletingSeasonRequiresConfirmationAndDeletesItsEntries()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var season = await service.CreateSeasonAsync(hopper.Id, Today().AddDays(-5), 0, true);
            var entry = RefillEntry.Regular(
                Guid.NewGuid(),
                season.Id,
                season.StartDate.AddDays(1),
                1,
                15);
            await new UnitOfWork(dbContext).RefillEntries.AddAsync(entry);
            await dbContext.SaveChangesAsync();

            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteSeasonAsync(season.Id, false));
            await service.DeleteSeasonAsync(season.Id, true);

            Assert.Empty(await service.GetSeasonsAsync(hopper.Id));
            Assert.Empty(await new UnitOfWork(dbContext).RefillEntries.GetAllAsync());
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task DefaultBagWeightIsPersistedAndDoesNotChangeHistoricalEntries()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var season = await service.CreateSeasonAsync(hopper.Id, Today().AddDays(-20), 0, true);

            Assert.Equal(15, await service.GetDefaultBagWeightKgAsync());
            var historical = await service.CreateRegularEntryAsync(
                season.Id,
                season.StartDate.AddDays(5),
                2);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeDefaultBagWeightKgAsync(0));
            await service.ChangeDefaultBagWeightKgAsync(20);
            var later = await service.CreateRegularEntryAsync(
                season.Id,
                season.StartDate.AddDays(10),
                3);

            var storedHistorical = await new UnitOfWork(dbContext).RefillEntries.GetByIdAsync(historical.Id);
            Assert.NotNull(storedHistorical);
            Assert.Equal(15, storedHistorical.BagWeightKg);
            Assert.Equal(30, storedHistorical.TotalKg);
            Assert.Equal(20, later.BagWeightKg);
            Assert.Equal(60, later.TotalKg);
            Assert.Equal(20, await service.GetDefaultBagWeightKgAsync());
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task RegularEntryCreationRejectsInvalidQuantitiesFutureDatesAndOverflow()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var season = await service.CreateSeasonAsync(hopper.Id, Today().AddDays(-10), 0, true);
            var entryDate = season.StartDate.AddDays(2);

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, entryDate, 0, 15));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, entryDate, 1, 0));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, Today().AddDays(1), 1, 15));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, entryDate, int.MaxValue, 2));

            var validEntry = await service.CreateRegularEntryAsync(season.Id, entryDate, 1, 15);
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, entryDate, 2, 15));

            var storedSeason = await new UnitOfWork(dbContext).Seasons.GetByIdAsync(season.Id);
            Assert.NotNull(storedSeason);
            Assert.Equal(2, storedSeason.Entries.Count);
            Assert.Contains(storedSeason.Entries, entry => entry.Id == validEntry.Id);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task RegularEntriesSupportBackdatingEditingAndConfirmedDeletionInClosedSeasons()
    {
        var databasePath = CreateDatabasePath();
        try
        {
            await using var dbContext = await CreateContextAsync(databasePath);
            var service = new SeasonManagementService(new UnitOfWork(dbContext));
            var hopper = await service.CreateHopperAsync("Main", 500);
            var season = await service.CreateSeasonAsync(hopper.Id, Today().AddDays(-30), 0, true);
            var laterDate = season.StartDate.AddDays(10);
            var later = await service.CreateRegularEntryAsync(season.Id, laterDate, 1, 15);
            var backdated = await service.CreateRegularEntryAsync(
                season.Id,
                season.StartDate.AddDays(5),
                2,
                15);
            var endDate = season.StartDate.AddDays(20);
            await service.CloseSeasonAsync(season.Id);

            var editedDate = season.StartDate.AddDays(7);
            await service.ChangeRegularEntryAsync(backdated.Id, editedDate, 3, 20);
            var storedSeason = await new UnitOfWork(dbContext).Seasons.GetByIdAsync(season.Id);
            Assert.NotNull(storedSeason);
            Assert.Equal(
                new[] { season.StartDate, editedDate, laterDate },
                storedSeason.Entries.Select(entry => entry.Date));
            var editedEntry = storedSeason.Entries.Single(entry => entry.Id == backdated.Id);
            Assert.Equal(3, editedEntry.BagCount);
            Assert.Equal(20, editedEntry.BagWeightKg);
            Assert.Equal(60, editedEntry.TotalKg);
            var afterEdit = storedSeason.CalculateConsumption(Today());
            Assert.Equal(75m, afterEdit.TotalConsumptionKg);
            Assert.Equal(
                new[] { editedDate, laterDate },
                afterEdit.Periods.Select(period => period.EndDate));

            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeRegularEntryAsync(backdated.Id, laterDate, 4, 20));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.ChangeRegularEntryAsync(backdated.Id, editedDate, int.MaxValue, 2));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.CreateRegularEntryAsync(season.Id, endDate, 1, 15));
            await Assert.ThrowsAsync<BusinessRuleException>(() =>
                service.DeleteRegularEntryAsync(backdated.Id, false));

            storedSeason = await new UnitOfWork(dbContext).Seasons.GetByIdAsync(season.Id);
            Assert.NotNull(storedSeason);
            Assert.Equal(75m, storedSeason.CalculateConsumption(Today()).TotalConsumptionKg);
            Assert.Equal(60, storedSeason.Entries.Single(entry => entry.Id == backdated.Id).TotalKg);

            await service.DeleteRegularEntryAsync(backdated.Id, true);
            storedSeason = await new UnitOfWork(dbContext).Seasons.GetByIdAsync(season.Id);
            Assert.NotNull(storedSeason);
            Assert.False(storedSeason.IsActive);
            Assert.Equal(
                new[] { RefillEntryType.SeasonStart, RefillEntryType.SeasonEnd },
                storedSeason.Entries.Select(entry => entry.Type));
            Assert.Equal(laterDate, storedSeason.EndDate);
            var afterDelete = storedSeason.CalculateConsumption(Today());
            Assert.Equal(15m, afterDelete.TotalConsumptionKg);
            Assert.Equal(laterDate, Assert.Single(afterDelete.Periods).EndDate);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    private static string CreateDatabasePath()
    {
        return Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");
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

    private static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }

    private static void DeleteDatabase(string databasePath)
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}
