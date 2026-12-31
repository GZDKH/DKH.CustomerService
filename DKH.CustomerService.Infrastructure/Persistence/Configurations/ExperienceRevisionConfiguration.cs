using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceRevisionConfiguration : IEntityTypeConfiguration<ExperienceRevisionEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceRevisionEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_revisions", table => table.HasCheckConstraint("ck_journal_revision_payload", "revision > 0 AND schema_version = 1 AND payload_hash ~ '^[0-9a-f]{64}$' AND octet_length(canonical_payload) <= 131072 AND jsonb_typeof(canonical_payload::jsonb) = 'object'"));
        builder.Property(row => row.AccountId).HasColumnName("account_id");
        builder.Property(row => row.EntryId).HasColumnName("entry_id");
        builder.Property(row => row.Revision).HasColumnName("revision");
        builder.Property(row => row.ProfileSnapshotId).HasColumnName("profile_snapshot_id");
        builder.Property(row => row.SchemaVersion).HasColumnName("schema_version");
        builder.Property(row => row.CanonicalPayload).HasColumnName("canonical_payload").HasColumnType("text").IsRequired();
        builder.Property(row => row.PayloadHash).HasColumnName("payload_hash").HasColumnType("text").IsRequired();
        builder.Property(row => row.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(row => row.IsDeletion).HasColumnName("is_deletion");
        builder.HasAlternateKey(row => new { row.AccountId, row.Id });
        builder.HasAlternateKey(row => new { row.AccountId, row.EntryId, row.Revision });
        builder.HasIndex(row => new { row.EntryId, row.Revision }).IsUnique().HasDatabaseName("ux_journal_entry_revision");
        builder.HasOne<CustomerAccountEntity>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExperienceProfileSnapshotEntity>().WithMany().HasForeignKey(row => row.ProfileSnapshotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(row => row.Observations).WithOne().HasForeignKey(row => new { row.AccountId, row.RevisionId })
            .HasPrincipalKey(row => new { row.AccountId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(row => row.Observations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
