using PelletMonitor.Domain;

namespace PelletMonitor.Application;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Remove(T entity);
}

public interface IHopperRepository : IRepository<Hopper>
{
}

public interface ISeasonRepository : IRepository<Season>
{
    Task<IReadOnlyList<Season>> GetChronologicalAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Season>> GetAllForHopperAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default);
}

public interface IRefillEntryRepository : IRepository<RefillEntry>
{
    Task<IReadOnlyList<RefillEntry>> GetChronologicalAsync(
        Guid seasonId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RefillEntry>> GetByDateRangeAsync(
        Guid seasonId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);
}

public interface ISettingsRepository : IRepository<Settings>
{
    Task<Settings?> GetCurrentAsync(CancellationToken cancellationToken = default);
}
