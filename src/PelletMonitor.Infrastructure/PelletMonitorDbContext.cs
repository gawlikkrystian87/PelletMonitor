using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;

namespace PelletMonitor.Infrastructure;

public sealed class PelletMonitorDbContext : DbContext, IUnitOfWork
{
    public PelletMonitorDbContext(DbContextOptions<PelletMonitorDbContext> options)
        : base(options)
    {
    }
}
