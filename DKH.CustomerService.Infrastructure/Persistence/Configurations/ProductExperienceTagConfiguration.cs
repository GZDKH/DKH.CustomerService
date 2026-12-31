using DKH.CustomerService.Domain.Entities.ProductCollection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ProductExperienceTagConfiguration : IEntityTypeConfiguration<ProductExperienceTagEntity>
{
    public void Configure(EntityTypeBuilder<ProductExperienceTagEntity> builder)
    {
        builder.ToTable("product_experience_tags");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ExperienceId).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.ExperienceId, x.Value }).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
