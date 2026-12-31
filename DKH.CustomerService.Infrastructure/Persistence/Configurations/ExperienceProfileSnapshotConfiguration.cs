using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceProfileSnapshotConfiguration : IEntityTypeConfiguration<ExperienceProfileSnapshotEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceProfileSnapshotEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_profile_snapshots", table =>
        {
            table.HasCheckConstraint("ck_journal_profile_binding", "(renderer_code = 'general' AND renderer_version = 1 AND catalog_id IS NULL AND category_id IS NULL) OR (renderer_code <> 'general' AND catalog_id IS NOT NULL AND category_id IS NOT NULL)");
            table.HasCheckConstraint("ck_journal_profile_schema", "schema_version = 1 AND renderer_version > 0 AND char_length(renderer_code) BETWEEN 1 AND 64 AND schema_hash ~ '^[0-9a-f]{64}$' AND octet_length(canonical_schema) <= 131072 AND jsonb_typeof(canonical_schema::jsonb) = 'object'");
        });
        builder.Property(row => row.RendererCode).HasColumnName("renderer_code").HasColumnType("text").IsRequired();
        builder.Property(row => row.RendererVersion).HasColumnName("renderer_version");
        builder.Property(row => row.CatalogId).HasColumnName("catalog_id");
        builder.Property(row => row.CategoryId).HasColumnName("category_id");
        builder.Property(row => row.SchemaVersion).HasColumnName("schema_version");
        builder.Property(row => row.SchemaHash).HasColumnName("schema_hash").HasColumnType("text").IsRequired();
        builder.Property(row => row.CanonicalSchema).HasColumnName("canonical_schema").HasColumnType("text").IsRequired();
        builder.HasIndex(row => row.SchemaHash).IsUnique().HasDatabaseName("ux_journal_profile_schema_hash");
        builder.HasData(new
        {
            Id = ExperienceProfileSnapshotEntity.GeneralV1Id,
            RendererCode = "general",
            RendererVersion = 1,
            CatalogId = (Guid?)null,
            CategoryId = (Guid?)null,
            SchemaVersion = 1,
            SchemaHash = ExperienceProfileSnapshotEntity.GeneralV1SchemaHash,
            CanonicalSchema = ExperienceProfileSnapshotEntity.GeneralV1CanonicalSchema,
            IsDeleted = false,
            CreationTime = DateTime.UnixEpoch,
        });
    }
}
