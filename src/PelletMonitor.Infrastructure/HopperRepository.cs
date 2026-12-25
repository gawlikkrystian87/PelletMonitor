using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class HopperRepository(PelletMonitorDbContext dbContext) : IHopperRepository
{
    public async Task<Hopper?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Hoppers
            .AsNoTracking()
            .SingleOrDefaultAsync(hopper => hopper.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Hopper>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Hoppers
            .AsNoTracking()
            .OrderBy(hopper => hopper.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Hopper entity, CancellationToken cancellationToken = default)
    {
        await dbContext.Hoppers.AddAsync(entity, cancellationToken);
    }

    public void Update(Hopper entity)
    {
        dbContext.Hoppers.Update(entity);
    }

    public void Remove(Hopper entity)
    {
        dbContext.Hoppers.Remove(entity);
    }
}
