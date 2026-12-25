using PelletMonitor.Domain;

namespace PelletMonitor.Application;

public sealed class SeasonManagementService(IUnitOfWork unitOfWork) : ISeasonManagementService
{
    public Task<IReadOnlyList<Hopper>> GetHoppersAsync(CancellationToken cancellationToken = default)
    {
        return unitOfWork.Hoppers.GetAllAsync(cancellationToken);
    }

    public Task<IReadOnlyList<Season>> GetSeasonsAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.Seasons.GetChronologicalAsync(hopperId, cancellationToken);
    }

    public async Task<Hopper> CreateHopperAsync(
        string name,
        int capacityKg,
        CancellationToken cancellationToken = default)
    {
        var hopper = new Hopper(Guid.NewGuid(), capacityKg, name);
        return await ExecuteTransactionAsync(async () =>
        {
            if ((await unitOfWork.Hoppers.GetAllAsync(cancellationToken)).Count > 0)
            {
                throw new BusinessRuleException("A hopper has already been set up.");
            }

            await unitOfWork.Hoppers.AddAsync(hopper, cancellationToken);
            return hopper;
        }, cancellationToken);
    }

    public async Task<Season> CreateSeasonAsync(
        Guid hopperId,
        DateOnly startDate,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteTransactionAsync(async () =>
        {
            var hopper = await unitOfWork.Hoppers.GetByIdAsync(hopperId, cancellationToken)
                ?? throw new BusinessRuleException("The selected hopper does not exist.");
            ValidateInitialState(initialQuantityKg, isHopperFull);
            ValidateNotFutureDate(startDate);

            var seasons = await unitOfWork.Seasons.GetChronologicalAsync(hopper.Id, cancellationToken);
            var previousSeason = seasons.LastOrDefault();
            if (previousSeason is { IsActive: true })
            {
                throw new BusinessRuleException("Close the active season before starting another season.");
            }

            if (previousSeason?.EndDate is { } previousEndDate && startDate <= previousEndDate)
            {
                throw new BusinessRuleException("A new season must start after the previous season ends.");
            }

            var season = new Season(Guid.NewGuid(), hopper.Id, Season.CreateName(startDate), startDate);
            season.AddEntry(RefillEntry.SeasonStart(
                Guid.NewGuid(),
                season.Id,
                startDate,
                initialQuantityKg,
                isHopperFull));
            await unitOfWork.Seasons.AddAsync(season, cancellationToken);
            return season;
        }, cancellationToken);
    }

    public async Task CloseSeasonAsync(
        Guid seasonId,
        DateOnly endDate,
        int bagCount,
        int bagWeightKg,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var season = await GetSeasonAsync(seasonId, cancellationToken);
            var laterSeasons = await GetLaterSeasonsAsync(season, cancellationToken);
            if (laterSeasons.Count > 0)
            {
                throw new BusinessRuleException("A season with later seasons cannot be closed.");
            }

            ValidateNotFutureDate(endDate);
            ValidatePositive(bagCount, "Bag count");
            ValidatePositive(bagWeightKg, "Bag weight");
            var endEntry = RefillEntry.SeasonEnd(
                Guid.NewGuid(),
                season.Id,
                endDate,
                bagCount,
                bagWeightKg);
            try
            {
                season.AddEntry(endEntry);
            }
            catch (InvalidOperationException exception)
            {
                throw new BusinessRuleException(exception.Message);
            }

            await SaveSeasonAsync(season, null, endEntry, cancellationToken);
        }, cancellationToken);
    }

    public async Task ChangeSeasonStartAsync(
        Guid seasonId,
        DateOnly startDate,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var season = await GetSeasonAsync(seasonId, cancellationToken);
            var seasons = await unitOfWork.Seasons.GetChronologicalAsync(season.HopperId, cancellationToken);
            var index = FindSeasonIndex(seasons, season.Id);
            ValidateInitialState(initialQuantityKg, isHopperFull);
            ValidateNotFutureDate(startDate);

            if (index > 0 &&
                (seasons[index - 1].EndDate is not { } previousEndDate || startDate <= previousEndDate))
            {
                throw new BusinessRuleException("SeasonStart must be later than the previous SeasonEnd.");
            }

            if (index + 1 < seasons.Count &&
                (startDate >= seasons[index + 1].StartDate ||
                 season.EndDate is { } endDate && endDate >= seasons[index + 1].StartDate))
            {
                throw new BusinessRuleException("The season must start and end before the next season starts.");
            }

            try
            {
                season.ChangeStart(startDate, initialQuantityKg, isHopperFull);
            }
            catch (InvalidOperationException exception)
            {
                throw new BusinessRuleException(exception.Message);
            }

            await SaveSeasonAsync(
                season,
                season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart),
                null,
                cancellationToken);
        }, cancellationToken);
    }

    public async Task ChangeSeasonInitialStateAsync(
        Guid seasonId,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            ValidateInitialState(initialQuantityKg, isHopperFull);
            var season = await GetSeasonAsync(seasonId, cancellationToken);
            season.ChangeInitialState(initialQuantityKg, isHopperFull);
            await SaveSeasonAsync(
                season,
                season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart),
                null,
                cancellationToken);
        }, cancellationToken);
    }

    public async Task ChangeSeasonEndDateAsync(
        Guid seasonId,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var season = await GetSeasonAsync(seasonId, cancellationToken);
            var laterSeasons = await GetLaterSeasonsAsync(season, cancellationToken);
            ValidateNotFutureDate(endDate);
            if (laterSeasons.Count > 0 && endDate >= laterSeasons[0].StartDate)
            {
                throw new BusinessRuleException("SeasonEnd must be earlier than the next SeasonStart.");
            }

            try
            {
                season.ChangeEndDate(endDate);
            }
            catch (InvalidOperationException exception)
            {
                throw new BusinessRuleException(exception.Message);
            }

            await SaveSeasonAsync(
                season,
                season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonEnd),
                null,
                cancellationToken);
        }, cancellationToken);
    }

    public async Task DeleteSeasonAsync(
        Guid seasonId,
        bool confirmed,
        CancellationToken cancellationToken = default)
    {
        if (!confirmed)
        {
            throw new BusinessRuleException("Confirm deleting the season and its entries.");
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var season = await GetSeasonAsync(seasonId, cancellationToken);
            unitOfWork.Seasons.Remove(season);
        }, cancellationToken);
    }

    private async Task<Season> GetSeasonAsync(Guid seasonId, CancellationToken cancellationToken)
    {
        return await unitOfWork.Seasons.GetByIdAsync(seasonId, cancellationToken)
            ?? throw new BusinessRuleException("The selected season does not exist.");
    }

    private async Task<IReadOnlyList<Season>> GetLaterSeasonsAsync(
        Season season,
        CancellationToken cancellationToken)
    {
        var seasons = await unitOfWork.Seasons.GetChronologicalAsync(season.HopperId, cancellationToken);
        var index = FindSeasonIndex(seasons, season.Id);
        return seasons.Skip(index + 1).ToArray();
    }

    private static int FindSeasonIndex(IReadOnlyList<Season> seasons, Guid seasonId)
    {
        for (var index = 0; index < seasons.Count; index++)
        {
            if (seasons[index].Id == seasonId)
            {
                return index;
            }
        }

        throw new BusinessRuleException("The selected season does not exist.");
    }

    private async Task SaveSeasonAsync(
        Season season,
        RefillEntry? changedEntry,
        RefillEntry? newEntry,
        CancellationToken cancellationToken)
    {
        unitOfWork.Seasons.Update(season);
        if (changedEntry is not null)
        {
            unitOfWork.RefillEntries.Update(changedEntry);
        }

        if (newEntry is not null)
        {
            await unitOfWork.RefillEntries.AddAsync(newEntry, cancellationToken);
        }
    }

    private async Task<T> ExecuteTransactionAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken)
        where T : class
    {
        T? result = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            result = await action();
        }, cancellationToken);
        return result ?? throw new InvalidOperationException("The transaction did not produce a result.");
    }

    private static void ValidateInitialState(int initialQuantityKg, bool isHopperFull)
    {
        if (initialQuantityKg < 0)
        {
            throw new BusinessRuleException("Initial quantity cannot be negative.");
        }

        if (isHopperFull && initialQuantityKg != 0)
        {
            throw new BusinessRuleException("A full hopper cannot have an initial quantity.");
        }
    }

    private static void ValidateNotFutureDate(DateOnly date)
    {
        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new BusinessRuleException("Season dates cannot be in the future.");
        }
    }

    private static void ValidatePositive(int value, string fieldName)
    {
        if (value <= 0)
        {
            throw new BusinessRuleException($"{fieldName} must be positive.");
        }
    }
}
