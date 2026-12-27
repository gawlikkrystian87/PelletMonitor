using PelletMonitor.Domain;

namespace PelletMonitor.Application;

public interface ISeasonManagementService
{
    Task<IReadOnlyList<Hopper>> GetHoppersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Season>> GetSeasonsAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default);

    Task<int> GetDefaultBagWeightKgAsync(CancellationToken cancellationToken = default);

    Task<Settings> GetSettingsAsync(CancellationToken cancellationToken = default);

    Task UpdateSettingsAsync(
        int defaultBagWeightKg,
        int hopperCapacityKg,
        string language,
        string theme,
        CancellationToken cancellationToken = default);

    Task ChangeDefaultBagWeightKgAsync(
        int bagWeightKg,
        CancellationToken cancellationToken = default);

    Task<Hopper> CreateHopperAsync(
        string name,
        int capacityKg,
        CancellationToken cancellationToken = default);

    Task<Season> CreateSeasonAsync(
        Guid hopperId,
        DateOnly startDate,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default);

    Task CloseSeasonAsync(
        Guid seasonId,
        CancellationToken cancellationToken = default);

    Task<RefillEntry> CreateRegularEntryAsync(
        Guid seasonId,
        DateOnly date,
        int bagCount,
        int? bagWeightKg = null,
        CancellationToken cancellationToken = default);

    Task ChangeRegularEntryAsync(
        Guid entryId,
        DateOnly date,
        int bagCount,
        int bagWeightKg,
        CancellationToken cancellationToken = default);

    Task DeleteRegularEntryAsync(
        Guid entryId,
        bool confirmed,
        CancellationToken cancellationToken = default);

    Task ChangeSeasonStartAsync(
        Guid seasonId,
        DateOnly startDate,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default);

    Task ChangeSeasonInitialStateAsync(
        Guid seasonId,
        int initialQuantityKg,
        bool isHopperFull,
        CancellationToken cancellationToken = default);

    Task ChangeSeasonEndAsync(
        Guid seasonId,
        DateOnly endDate,
        int bagCount,
        int bagWeightKg,
        CancellationToken cancellationToken = default);

    Task ChangeSeasonEndToRegularAsync(
        Guid seasonId,
        DateOnly endDate,
        int bagCount,
        int bagWeightKg,
        CancellationToken cancellationToken = default);

    Task DeleteSeasonAsync(
        Guid seasonId,
        bool confirmed,
        CancellationToken cancellationToken = default);
}
