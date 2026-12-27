using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class BackupService(PelletMonitorDbContext dbContext) : IBackupService
{
    private const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public async Task ExportAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var hoppers = await dbContext.Hoppers
            .AsNoTracking()
            .OrderBy(hopper => hopper.Id)
            .ToListAsync(cancellationToken);
        var seasons = await dbContext.Seasons
            .Include("_entries")
            .AsNoTracking()
            .OrderBy(season => season.StartDate)
            .ThenBy(season => season.Id)
            .ToListAsync(cancellationToken);
        var settings = await dbContext.Settings
            .AsNoTracking()
            .OrderBy(value => value.Id)
            .ToListAsync(cancellationToken);

        var backup = new BackupDocument
        {
            SchemaVersion = CurrentSchemaVersion,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Hoppers = hoppers.Select(hopper => new BackupHopper
            {
                Id = hopper.Id,
                Name = hopper.Name,
                CapacityKg = hopper.CapacityKg
            }).ToList(),
            Seasons = seasons.Select(season => new BackupSeason
            {
                Id = season.Id,
                HopperId = season.HopperId,
                Name = season.Name,
                StartDate = season.StartDate,
                EndDate = season.EndDate,
                Entries = season.Entries
                    .OrderBy(entry => entry.Date)
                    .ThenBy(entry => entry.Id)
                    .Select(entry => new BackupEntry
                    {
                        Id = entry.Id,
                        Date = entry.Date,
                        Type = entry.Type,
                        BagCount = entry.BagCount,
                        BagWeightKg = entry.BagWeightKg,
                        InitialQuantityKg = entry.InitialQuantityKg,
                        IsHopperFull = entry.IsHopperFull
                    })
                    .ToList()
            }).ToList(),
            Settings = settings.Select(value => new BackupSettings
            {
                Id = value.Id,
                DefaultBagWeightKg = value.DefaultBagWeightKg,
                HopperCapacityKg = value.HopperCapacityKg,
                Language = value.Language,
                Theme = value.Theme
            }).ToList()
        };

        await JsonSerializer.SerializeAsync(destination, backup, JsonOptions, cancellationToken);
        await destination.FlushAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ImportAsync(Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        BackupDocument backup;
        try
        {
            backup = await JsonSerializer.DeserializeAsync<BackupDocument>(
                    source,
                    JsonOptions,
                    cancellationToken)
                ?? throw new BackupFormatException(isUnsupportedVersion: false);
        }
        catch (JsonException exception)
        {
            throw new BackupFormatException(isUnsupportedVersion: false, exception);
        }

        if (backup.SchemaVersion != CurrentSchemaVersion)
        {
            throw new BackupFormatException(isUnsupportedVersion: true);
        }

        var restoredData = CreateDomainData(backup);
        if (dbContext.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("The database has unsaved changes and cannot be replaced.");
        }

        dbContext.ChangeTracker.Clear();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.RefillEntries.ExecuteDeleteAsync(cancellationToken);
            await dbContext.Seasons.ExecuteDeleteAsync(cancellationToken);
            await dbContext.Hoppers.ExecuteDeleteAsync(cancellationToken);
            await dbContext.Settings.ExecuteDeleteAsync(cancellationToken);

            dbContext.Hoppers.AddRange(restoredData.Hoppers);
            dbContext.Seasons.AddRange(restoredData.Seasons);
            dbContext.Settings.AddRange(restoredData.Settings);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            dbContext.ChangeTracker.Clear();
        }
    }

    private static RestoredData CreateDomainData(BackupDocument backup)
    {
        if (backup.CreatedAtUtc == default ||
            backup.Hoppers is null ||
            backup.Seasons is null ||
            backup.Settings is null ||
            backup.Settings.Count > 1)
        {
            throw new BackupFormatException(isUnsupportedVersion: false);
        }

        try
        {
            var hoppers = backup.Hoppers
                .Select(hopper => new Hopper(hopper.Id, hopper.CapacityKg, hopper.Name))
                .ToList();
            EnsureUniqueIds(hoppers.Select(hopper => hopper.Id));
            var hopperIds = hoppers.Select(hopper => hopper.Id).ToHashSet();

            var seasons = new List<Season>();
            var entryIds = new HashSet<Guid>();
            foreach (var sourceSeason in backup.Seasons)
            {
                if (!hopperIds.Contains(sourceSeason.HopperId) || sourceSeason.Entries is null)
                {
                    throw new InvalidOperationException("A season references missing or invalid data.");
                }

                if (!sourceSeason.Entries.Any(entry => entry.Type == RefillEntryType.SeasonStart))
                {
                    throw new InvalidOperationException("Every season must contain a season start entry.");
                }

                var season = new Season(
                    sourceSeason.Id,
                    sourceSeason.HopperId,
                    sourceSeason.Name,
                    sourceSeason.StartDate);

                foreach (var sourceEntry in sourceSeason.Entries.OrderBy(entry => entry.Date))
                {
                    if (!entryIds.Add(sourceEntry.Id))
                    {
                        throw new InvalidOperationException("Backup entry identifiers must be unique.");
                    }

                    season.AddEntry(CreateEntry(sourceEntry, season.Id));
                }

                if (season.EndDate != sourceSeason.EndDate)
                {
                    throw new InvalidOperationException("Season end date does not match its entries.");
                }

                seasons.Add(season);
            }

            EnsureUniqueIds(seasons.Select(season => season.Id));
            ValidateSeasonChronology(hoppers, seasons);

            var settings = backup.Settings
                .Select(value => new Settings(
                    value.Id,
                    value.DefaultBagWeightKg,
                    value.HopperCapacityKg,
                    value.Language,
                    value.Theme))
                .ToList();
            EnsureUniqueIds(settings.Select(value => value.Id));

            return new RestoredData(hoppers, seasons, settings);
        }
        catch (BackupFormatException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or OverflowException or NullReferenceException)
        {
            throw new BackupFormatException(isUnsupportedVersion: false, exception);
        }
    }

    private static RefillEntry CreateEntry(BackupEntry entry, Guid seasonId)
    {
        return entry.Type switch
        {
            RefillEntryType.SeasonStart => RefillEntry.SeasonStart(
                entry.Id,
                seasonId,
                entry.Date,
                entry.InitialQuantityKg,
                entry.IsHopperFull),
            RefillEntryType.Regular => RefillEntry.Regular(
                entry.Id,
                seasonId,
                entry.Date,
                entry.BagCount,
                entry.BagWeightKg),
            RefillEntryType.SeasonEnd => RefillEntry.SeasonEnd(
                entry.Id,
                seasonId,
                entry.Date,
                entry.BagCount,
                entry.BagWeightKg),
            _ => throw new InvalidOperationException("The backup contains an unknown entry type.")
        };
    }

    private static void ValidateSeasonChronology(
        IReadOnlyList<Hopper> hoppers,
        IReadOnlyList<Season> seasons)
    {
        foreach (var hopper in hoppers)
        {
            Season? previousSeason = null;
            foreach (var season in seasons
                         .Where(season => season.HopperId == hopper.Id)
                         .OrderBy(season => season.StartDate))
            {
                if (previousSeason is not null &&
                    (previousSeason.EndDate is null || season.StartDate <= previousSeason.EndDate.Value))
                {
                    throw new InvalidOperationException("Seasons overlap or are out of chronological order.");
                }

                previousSeason = season;
            }
        }
    }

    private static void EnsureUniqueIds(IEnumerable<Guid> ids)
    {
        var seen = new HashSet<Guid>();
        if (ids.Any(id => !seen.Add(id)))
        {
            throw new InvalidOperationException("Backup identifiers must be unique.");
        }
    }

    private sealed record RestoredData(
        List<Hopper> Hoppers,
        List<Season> Seasons,
        List<Settings> Settings);

    private sealed class BackupDocument
    {
        public required int SchemaVersion { get; init; }

        public required DateTimeOffset CreatedAtUtc { get; init; }

        public required List<BackupHopper> Hoppers { get; init; }

        public required List<BackupSeason> Seasons { get; init; }

        public required List<BackupSettings> Settings { get; init; }
    }

    private sealed class BackupHopper
    {
        public required Guid Id { get; init; }

        public required string Name { get; init; }

        public required int CapacityKg { get; init; }
    }

    private sealed class BackupSeason
    {
        public required Guid Id { get; init; }

        public required Guid HopperId { get; init; }

        public required string Name { get; init; }

        public required DateOnly StartDate { get; init; }

        public DateOnly? EndDate { get; init; }

        public required List<BackupEntry> Entries { get; init; }
    }

    private sealed class BackupEntry
    {
        public required Guid Id { get; init; }

        public required DateOnly Date { get; init; }

        public required RefillEntryType Type { get; init; }

        public required int BagCount { get; init; }

        public required int BagWeightKg { get; init; }

        public required int InitialQuantityKg { get; init; }

        public required bool IsHopperFull { get; init; }
    }

    private sealed class BackupSettings
    {
        public required Guid Id { get; init; }

        public required int DefaultBagWeightKg { get; init; }

        public required int HopperCapacityKg { get; init; }

        public required string Language { get; init; }

        public required string Theme { get; init; }
    }
}
