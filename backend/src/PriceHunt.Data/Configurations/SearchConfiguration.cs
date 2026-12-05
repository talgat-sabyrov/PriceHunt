using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceHunt.Data.Entities;

namespace PriceHunt.Data.Configurations;

public class SearchConfiguration : IEntityTypeConfiguration<SearchEntity>
{
    public void Configure(EntityTypeBuilder<SearchEntity> builder)
    {
        builder.ToTable("Searches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FromLocation).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ToLocation).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        // stored as "SUP1,SUP2,..." - we never query by it, it's just for the record
        builder.Property(x => x.Suppliers)
            .HasConversion(
                v => string.Join(',', v),
                v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                new ValueComparer<List<string>>(
                    (a, b) => a!.SequenceEqual(b!),
                    v => v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    v => v.ToList()))
            .HasMaxLength(500);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasMany(x => x.Responses)
            .WithOne(x => x.Search)
            .HasForeignKey(x => x.SearchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
