using Microsoft.EntityFrameworkCore;
using PriceHunt.Data.Entities;

namespace PriceHunt.Data;

public class PriceHuntDbContext : DbContext
{
    public PriceHuntDbContext(DbContextOptions<PriceHuntDbContext> options) : base(options)
    {
    }

    public DbSet<SearchEntity> Searches => Set<SearchEntity>();
    public DbSet<SupplierResponseEntity> SupplierResponses => Set<SupplierResponseEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PriceHuntDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // everything is saved in UTC, but SQLite loses the Kind on the way back
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }
}
