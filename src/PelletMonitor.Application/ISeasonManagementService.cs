using PelletMonitor.Domain;

namespace PelletMonitor.Application;

public interface ISeasonManagementService
{
    Task<IReadOnlyList<Hopper>> GetHoppersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Season>> GetSeasonsAsync(
        Guid hopperId,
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
        DateOnly endDate,
        int bagCount,
        int bagWeightKg,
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

    Task ChangeSeasonEndDateAsync(
        Guid seasonId,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    Task DeleteSeasonAsync(
        Guid seasonId,
        bool confirmed,
        CancellationToken cancellationToken = default);
}
