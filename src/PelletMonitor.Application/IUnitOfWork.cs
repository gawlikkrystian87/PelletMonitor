namespace PelletMonitor.Application;

public interface IUnitOfWork
{
    IHopperRepository Hoppers { get; }

    ISeasonRepository Seasons { get; }

    IRefillEntryRepository RefillEntries { get; }

    ISettingsRepository Settings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken = default);
}
