using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using PelletMonitor.Domain;
using PelletMonitor.Infrastructure;

namespace PelletMonitor.Application.Tests;

public sealed class PelletMonitorDatabaseTests
{
    [Fact]
    public async Task InitializeCreatesDatabaseAndMigratesOnce()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using (var dbContext = CreateContext(databasePath))
            {
                await DatabaseInitializer.InitializeAsync(dbContext);
            }

            await using (var dbContext = CreateContext(databasePath))
            {
                await DatabaseInitializer.InitializeAsync(dbContext);
                await dbContext.Hoppers.AddAsync(new Hopper(Guid.NewGuid(), 500, "Main"));
                await dbContext.SaveChangesAsync();

                Assert.Single(await dbContext.Hoppers.ToListAsync());
            }

            await using (var dbContext = CreateContext(databasePath))
            {
                await DatabaseInitializer.InitializeAsync(dbContext);
                Assert.Single(await dbContext.Hoppers.ToListAsync());
                Assert.True((await dbContext.Database.GetAppliedMigrationsAsync()).Any());
            }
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
    public async Task DuplicateEntryDateWithinSeasonIsBlockedByDatabase()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = CreateContext(databasePath);
            await DatabaseInitializer.InitializeAsync(dbContext);

            var hopper = new Hopper(Guid.NewGuid(), 500);
            var season = new Season(Guid.NewGuid(), hopper.Id, "Winter",
                DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10));
            var date = season.StartDate.AddDays(5);

            dbContext.Hoppers.Add(hopper);
            dbContext.Seasons.Add(season);
            await dbContext.SaveChangesAsync();

            dbContext.RefillEntries.Add(RefillEntry.Regular(
                Guid.NewGuid(), season.Id, date, 1, 15));
            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();
            dbContext.RefillEntries.Add(RefillEntry.Regular(
                Guid.NewGuid(), season.Id, date, 2, 15));

            await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync());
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
    public async Task FullHopperMigrationPreservesLegacySeasonStartMeaning()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = CreateContext(databasePath);
            var migrator = dbContext.Database.GetService<IMigrator>();
            await migrator.MigrateAsync("20261225121405_InitialCreate");

            var hopperId = Guid.NewGuid();
            var seasonId = Guid.NewGuid();
            var startId = Guid.NewGuid();
            var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Hoppers (Id, CapacityKg, Name) VALUES ({hopperId}, 500, 'Main');");
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Seasons (Id, HopperId, Name, StartDate, EndDate) VALUES ({seasonId}, {hopperId}, '2026/2027', {startDate}, NULL);");
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO RefillEntries (Id, SeasonId, Date, Type, BagCount, BagWeightKg, InitialQuantityKg, TotalKg) VALUES ({startId}, {seasonId}, {startDate}, 0, 0, 0, 0, 0);");

            await migrator.MigrateAsync();

            var migratedEntry = await dbContext.RefillEntries.SingleAsync();
            Assert.True(migratedEntry.IsHopperFull);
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
    public async Task RepositoriesReturnChronologicalEntriesAndDateRange()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = CreateContext(databasePath);
            await DatabaseInitializer.InitializeAsync(dbContext);
            var unitOfWork = new UnitOfWork(dbContext);

            var hopper = new Hopper(Guid.NewGuid(), 500);
            var season = new Season(
                Guid.NewGuid(),
                hopper.Id,
                "Winter",
                DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-20));
            var start = RefillEntry.SeasonStart(
                Guid.NewGuid(),
                season.Id,
                season.StartDate,
                100);
            var regularOne = RefillEntry.Regular(
                Guid.NewGuid(),
                season.Id,
                season.StartDate.AddDays(5),
                1,
                15);
            var regularTwo = RefillEntry.Regular(
                Guid.NewGuid(),
                season.Id,
                season.StartDate.AddDays(10),
                2,
                15);

            season.AddEntry(start);
            season.AddEntry(regularOne);
            season.AddEntry(regularTwo);

            await unitOfWork.Hoppers.AddAsync(hopper);
            await unitOfWork.Seasons.AddAsync(season);
            await unitOfWork.SaveChangesAsync();

            var seasons = await unitOfWork.Seasons.GetChronologicalAsync(hopper.Id);
            var entries = await unitOfWork.RefillEntries.GetChronologicalAsync(season.Id);
            var range = await unitOfWork.RefillEntries.GetByDateRangeAsync(
                season.Id,
                season.StartDate.AddDays(4),
                season.StartDate.AddDays(6));

            Assert.Single(seasons);
            Assert.Equal(
                new[] { season.StartDate, regularOne.Date, regularTwo.Date },
                entries.Select(entry => entry.Date));
            Assert.Single(range);
            Assert.Equal(regularOne.Id, range[0].Id);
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
    public async Task ExecuteInTransactionRollsBackPartialChanges()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"pellet-monitor-{Guid.NewGuid():N}.db");

        try
        {
            await using var dbContext = CreateContext(databasePath);
            await DatabaseInitializer.InitializeAsync(dbContext);
            var unitOfWork = new UnitOfWork(dbContext);
            var hopper = new Hopper(Guid.NewGuid(), 500);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    await unitOfWork.Hoppers.AddAsync(hopper);
                    await unitOfWork.SaveChangesAsync();
                    throw new InvalidOperationException("Force rollback");
                }));

            dbContext.ChangeTracker.Clear();
            Assert.Empty(await unitOfWork.Hoppers.GetAllAsync());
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

    private static PelletMonitorDbContext CreateContext(string databasePath)
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        return new PelletMonitorDbContext(options);
    }
}
