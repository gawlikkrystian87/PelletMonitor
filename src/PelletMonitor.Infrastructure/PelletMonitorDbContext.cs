using Microsoft.EntityFrameworkCore;
using PelletMonitor.Domain;

namespace PelletMonitor.Infrastructure;

public sealed class PelletMonitorDbContext : DbContext
{
    public PelletMonitorDbContext(DbContextOptions<PelletMonitorDbContext> options)
        : base(options)
    {
    }

    public DbSet<Hopper> Hoppers => Set<Hopper>();

    public DbSet<Season> Seasons => Set<Season>();

    public DbSet<RefillEntry> RefillEntries => Set<RefillEntry>();

    public DbSet<Settings> Settings => Set<Settings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Hopper>(entity =>
        {
            entity.HasKey(hopper => hopper.Id);
            entity.Property(hopper => hopper.Name).IsRequired().HasMaxLength(200);
            entity.Property(hopper => hopper.CapacityKg).IsRequired();
            entity.ToTable("Hoppers", table =>
                table.HasCheckConstraint("CK_Hoppers_CapacityKg_Positive", "\"CapacityKg\" > 0"));
        });

        modelBuilder.Entity<Season>(entity =>
        {
            entity.HasKey(season => season.Id);
            entity.Property(season => season.HopperId).IsRequired();
            entity.Property(season => season.Name).IsRequired().HasMaxLength(200);
            entity.Property(season => season.StartDate).IsRequired();
            entity.Property(season => season.EndDate);
            entity.Ignore(season => season.Entries);

            entity.HasOne<Hopper>()
                .WithMany()
                .HasForeignKey(season => season.HopperId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany<RefillEntry>("_entries")
                .WithOne()
                .HasForeignKey(entry => entry.SeasonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation("_entries").UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.ToTable("Seasons");
        });

        modelBuilder.Entity<RefillEntry>(entity =>
        {
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.SeasonId).IsRequired();
            entity.Property(entry => entry.Date).IsRequired();
            entity.Property(entry => entry.Type).IsRequired();
            entity.Property(entry => entry.BagCount).IsRequired();
            entity.Property(entry => entry.BagWeightKg).IsRequired();
            entity.Property(entry => entry.InitialQuantityKg).IsRequired();
            entity.Property(entry => entry.IsHopperFull).IsRequired();
            entity.Property(entry => entry.TotalKg).IsRequired();

            entity.HasIndex(entry => new { entry.SeasonId, entry.Date }).IsUnique();
            entity.ToTable("RefillEntries");
        });

        modelBuilder.Entity<Settings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.Property(settings => settings.DefaultBagWeightKg).IsRequired();
            entity.Property(settings => settings.HopperCapacityKg).IsRequired();
            entity.Property(settings => settings.Language).IsRequired().HasMaxLength(10);
            entity.Property(settings => settings.Theme).IsRequired().HasMaxLength(20);
            entity.ToTable("Settings", table =>
            {
                table.HasCheckConstraint("CK_Settings_DefaultBagWeightKg_Positive", "\"DefaultBagWeightKg\" > 0");
                table.HasCheckConstraint("CK_Settings_HopperCapacityKg_Positive", "\"HopperCapacityKg\" > 0");
            });
        });
    }
}
