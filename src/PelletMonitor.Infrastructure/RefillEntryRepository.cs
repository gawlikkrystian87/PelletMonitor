using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class RefillEntryRepository(PelletMonitorDbContext dbContext) : IRefillEntryRepository
{
    public async Task<RefillEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.RefillEntries
            .AsNoTracking()
            .SingleOrDefaultAsync(entry => entry.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<RefillEntry>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.RefillEntries
            .AsNoTracking()
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefillEntry>> GetChronologicalAsync(
        Guid seasonId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.RefillEntries
            .AsNoTracking()
            .Where(entry => entry.SeasonId == seasonId)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefillEntry>> GetByDateRangeAsync(
        Guid seasonId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot be before start date.");
        }

        return await dbContext.RefillEntries
            .AsNoTracking()
            .Where(entry => entry.SeasonId == seasonId &&
                entry.Date >= startDate &&
                entry.Date <= endDate)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(RefillEntry entity, CancellationToken cancellationToken = default)
    {
        await dbContext.RefillEntries.AddAsync(entity, cancellationToken);
    }

    public void Update(RefillEntry entity)
    {
        var trackedEntity = dbContext.RefillEntries.Local
            .SingleOrDefault(existing => existing.Id == entity.Id);
        if (trackedEntity is not null && !ReferenceEquals(trackedEntity, entity))
        {
            dbContext.Entry(trackedEntity).CurrentValues.SetValues(entity);
            return;
        }

        dbContext.RefillEntries.Update(entity);
    }

    public void Remove(RefillEntry entity)
    {
        dbContext.RefillEntries.Remove(entity);
    }
}
