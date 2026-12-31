using DKH.CustomerService.Domain.Entities.ProductCollection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ProductExperienceObservationConfiguration : IEntityTypeConfiguration<ProductExperienceObservationEntity>
{
    public void Configure(EntityTypeBuilder<ProductExperienceObservationEntity> builder)
    {
        builder.ToTable("product_experience_observations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ExperienceId).IsRequired();
        builder.Property(x => x.DefinitionId).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ValueType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.TextValue).HasMaxLength(2000);
        builder.Property(x => x.DecimalValue).HasPrecision(18, 6);
        builder.Property(x => x.UnitCode).HasMaxLength(32);
        builder.HasIndex(x => new { x.ExperienceId, x.DefinitionId, x.Role }).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
