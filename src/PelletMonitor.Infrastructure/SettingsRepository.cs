using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class SettingsRepository(PelletMonitorDbContext dbContext) : ISettingsRepository
{
    public async Task<Settings?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Settings
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<Settings?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Settings
            .AsNoTracking()
            .SingleOrDefaultAsync(settings => settings.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Settings>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Settings
            .AsNoTracking()
            .OrderBy(settings => settings.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Settings entity, CancellationToken cancellationToken = default)
    {
        await dbContext.Settings.AddAsync(entity, cancellationToken);
    }

    public void Update(Settings entity)
    {
        dbContext.Settings.Update(entity);
    }

    public void Remove(Settings entity)
    {
        dbContext.Settings.Remove(entity);
    }
}
