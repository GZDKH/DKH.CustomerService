using DKH.CustomerService.Domain.Entities.ProductCollection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ProductExperienceConfiguration : IEntityTypeConfiguration<ProductExperienceEntity>
{
    public void Configure(EntityTypeBuilder<ProductExperienceEntity> builder)
    {
        builder.ToTable("product_collection_experiences");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CollectionItemId).IsRequired();
        builder.Property(x => x.ExperiencedAt);
        builder.Property(x => x.PersonalText).HasMaxLength(7000);
        builder.Property(x => x.Recommendation).HasMaxLength(2000);
        builder.HasIndex(x => x.CollectionItemId).IsUnique().HasFilter("\"IsDeleted\" = false");
        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasMany(x => x.Observations)
            .WithOne()
            .HasForeignKey(x => x.ExperienceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Tags)
            .WithOne()
            .HasForeignKey(x => x.ExperienceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
