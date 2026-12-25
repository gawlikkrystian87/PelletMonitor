using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;

namespace PelletMonitor.Infrastructure;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly PelletMonitorDbContext _dbContext;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(PelletMonitorDbContext dbContext)
    {
        _dbContext = dbContext;
        Hoppers = new HopperRepository(dbContext);
        Seasons = new SeasonRepository(dbContext);
        RefillEntries = new RefillEntryRepository(dbContext);
        Settings = new SettingsRepository(dbContext);
    }

    public IHopperRepository Hoppers { get; }

    public ISeasonRepository Seasons { get; }

    public IRefillEntryRepository RefillEntries { get; }

    public ISettingsRepository Settings { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active.");
        }

        _transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("No transaction is active.");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
        _dbContext.ChangeTracker.Clear();
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
        _dbContext.ChangeTracker.Clear();
    }

    public async Task ExecuteInTransactionAsync(
        Func<Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        await BeginTransactionAsync(cancellationToken);
        try
        {
            await action();
            await CommitTransactionAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await RollbackTransactionAsync(cancellationToken);
            throw new PersistenceException("The data could not be saved.", exception);
        }
        catch
        {
            await RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
