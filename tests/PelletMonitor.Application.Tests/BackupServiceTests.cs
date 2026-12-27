using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;
using PelletMonitor.Infrastructure;

namespace PelletMonitor.Application.Tests;

public sealed class BackupServiceTests
{
    [Fact]
    public async Task ImportReplacesAllDataWithTheExportedSnapshot()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var dbContext = CreateContext(connection);
        await DatabaseInitializer.InitializeAsync(dbContext);

        var hopper = new Hopper(Guid.NewGuid(), 500, "Main");
        var season = CreateClosedSeason(hopper.Id);
        var settings = new Settings(Guid.NewGuid(), 15, 500, "en", "Light");
        dbContext.AddRange(hopper, season, settings);
        await dbContext.SaveChangesAsync();

        var backupService = new BackupService(dbContext);
        await using var backup = new MemoryStream();
        await backupService.ExportAsync(backup);

        dbContext.ChangeTracker.Clear();
        await dbContext.RefillEntries.ExecuteDeleteAsync();
        await dbContext.Seasons.ExecuteDeleteAsync();
        await dbContext.Hoppers.ExecuteDeleteAsync();
        await dbContext.Settings.ExecuteDeleteAsync();
        var existingHopper = new Hopper(Guid.NewGuid(), 750, "Existing");
        dbContext.Hoppers.Add(existingHopper);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        backup.Position = 0;
        await backupService.ImportAsync(backup);

        Assert.Equal(hopper.Id, (await dbContext.Hoppers.SingleAsync()).Id);
        var restoredSeason = await dbContext.Seasons
            .Include("_entries")
            .SingleAsync();
        Assert.Equal(season.Id, restoredSeason.Id);
        Assert.Equal(3, restoredSeason.Entries.Count);
        Assert.Equal(season.EndDate, restoredSeason.EndDate);
        var restoredSettings = await dbContext.Settings.SingleAsync();
        Assert.Equal("en", restoredSettings.Language);
        Assert.Equal("Light", restoredSettings.Theme);
    }

    [Fact]
    public async Task ImportRejectsInvalidBackupWithoutChangingExistingData()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var dbContext = CreateContext(connection);
        await DatabaseInitializer.InitializeAsync(dbContext);

        var existingHopper = new Hopper(Guid.NewGuid(), 500, "Existing");
        dbContext.Hoppers.Add(existingHopper);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var backupDocument = JsonNode.Parse(await ExportSampleBackupAsync(dbContext))!;
        backupDocument["hoppers"]![0]!["capacityKg"] = 0;
        await using var source = new MemoryStream(Encoding.UTF8.GetBytes(backupDocument.ToJsonString()));

        await Assert.ThrowsAsync<BackupFormatException>(() =>
            new BackupService(dbContext).ImportAsync(source));

        var remainingHoppers = await dbContext.Hoppers.ToListAsync();
        Assert.Equal(2, remainingHoppers.Count);
        Assert.Contains(remainingHoppers, hopper => hopper.Id == existingHopper.Id);
    }

    [Fact]
    public async Task ImportRejectsUnsupportedSchemaWithoutChangingExistingData()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var dbContext = CreateContext(connection);
        await DatabaseInitializer.InitializeAsync(dbContext);

        var existingHopper = new Hopper(Guid.NewGuid(), 500, "Existing");
        dbContext.Hoppers.Add(existingHopper);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var backupDocument = JsonNode.Parse(await ExportSampleBackupAsync(dbContext))!;
        backupDocument["schemaVersion"] = 2;
        await using var source = new MemoryStream(Encoding.UTF8.GetBytes(backupDocument.ToJsonString()));

        var exception = await Assert.ThrowsAsync<BackupFormatException>(() =>
            new BackupService(dbContext).ImportAsync(source));

        Assert.True(exception.IsUnsupportedVersion);
        var remainingHoppers = await dbContext.Hoppers.ToListAsync();
        Assert.Equal(2, remainingHoppers.Count);
        Assert.Contains(remainingHoppers, hopper => hopper.Id == existingHopper.Id);
    }

    [Fact]
    public async Task ImportRollsBackWhenDatabaseRejectsReplacementData()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var dbContext = CreateContext(connection);
        await DatabaseInitializer.InitializeAsync(dbContext);

        var existingHopper = new Hopper(Guid.NewGuid(), 500, "Existing");
        dbContext.Hoppers.Add(existingHopper);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var backupJson = await ExportSampleBackupAsync(dbContext);
        var existingIds = await dbContext.Hoppers
            .Select(hopper => hopper.Id)
            .OrderBy(id => id)
            .ToListAsync();
        await dbContext.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER RejectBackupHopper BEFORE INSERT ON Hoppers " +
            "BEGIN SELECT RAISE(ABORT, 'Test restore failure'); END;");
        await using var source = new MemoryStream(Encoding.UTF8.GetBytes(backupJson));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new BackupService(dbContext).ImportAsync(source));

        var remainingIds = await dbContext.Hoppers
            .Select(hopper => hopper.Id)
            .OrderBy(id => id)
            .ToListAsync();
        Assert.Equal(existingIds, remainingIds);
    }

    private static async Task<string> ExportSampleBackupAsync(PelletMonitorDbContext dbContext)
    {
        var hopper = new Hopper(Guid.NewGuid(), 500, "Backup");
        var season = CreateClosedSeason(hopper.Id);
        dbContext.AddRange(hopper, season, new Settings(Guid.NewGuid(), 15, 500));
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        await using var stream = new MemoryStream();
        await new BackupService(dbContext).ExportAsync(stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Season CreateClosedSeason(Guid hopperId)
    {
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var endDate = startDate.AddDays(9);
        var season = new Season(Guid.NewGuid(), hopperId, "Winter", startDate);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), season.Id, startDate, 100, false));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(5), 2, 15));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), season.Id, endDate, 1, 15));
        return season;
    }

    private static async Task<SqliteConnection> CreateOpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static PelletMonitorDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite(connection)
            .Options;
        return new PelletMonitorDbContext(options);
    }
}
