using Microsoft.EntityFrameworkCore;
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

    private static PelletMonitorDbContext CreateContext(string databasePath)
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        return new PelletMonitorDbContext(options);
    }
}
