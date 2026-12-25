using Microsoft.EntityFrameworkCore;

namespace PelletMonitor.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        PelletMonitorDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
