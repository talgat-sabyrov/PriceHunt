using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceHunt.Data.Entities;

namespace PriceHunt.Data.Configurations;

public class SupplierResponseConfiguration : IEntityTypeConfiguration<SupplierResponseEntity>
{
    public void Configure(EntityTypeBuilder<SupplierResponseEntity> builder)
    {
        builder.ToTable("SupplierResponses");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SupplierCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.SupplierName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Error).HasMaxLength(500);

        // SQLite can't ORDER BY decimal, so keep it as REAL
        builder.Property(x => x.Price).HasConversion<double?>();

        builder.HasIndex(x => x.Timestamp);
        builder.HasIndex(x => x.SupplierCode);
    }
}
