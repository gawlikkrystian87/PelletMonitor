using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class SeasonRepository(PelletMonitorDbContext dbContext) : ISeasonRepository
{
    public async Task<Season?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Seasons
            .Include("_entries")
            .AsNoTracking()
            .SingleOrDefaultAsync(season => season.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Season>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Seasons
            .Include("_entries")
            .AsNoTracking()
            .OrderBy(season => season.StartDate)
            .ThenBy(season => season.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Season>> GetChronologicalAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Seasons
            .Include("_entries")
            .AsNoTracking()
            .Where(season => season.HopperId == hopperId)
            .OrderBy(season => season.StartDate)
            .ThenBy(season => season.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Season>> GetAllForHopperAsync(
        Guid hopperId,
        CancellationToken cancellationToken = default)
    {
        return await GetChronologicalAsync(hopperId, cancellationToken);
    }

    public async Task AddAsync(Season entity, CancellationToken cancellationToken = default)
    {
        await dbContext.Seasons.AddAsync(entity, cancellationToken);
    }

    public void Update(Season entity)
    {
        dbContext.Entry(entity).State = EntityState.Modified;
    }

    public void Remove(Season entity)
    {
        dbContext.Entry(entity).State = EntityState.Deleted;
    }
}
