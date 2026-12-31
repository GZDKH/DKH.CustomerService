using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceEntryConfiguration : IEntityTypeConfiguration<ExperienceEntryEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceEntryEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_entries", table =>
        {
            table.HasCheckConstraint("ck_journal_entry_target", "((product_id IS NOT NULL)::int + (unknown_reference_id IS NOT NULL)::int) = 1 AND (release_id IS NULL OR product_id IS NOT NULL)");
            table.HasCheckConstraint("ck_journal_entry_revision", "current_revision > 0");
            table.HasCheckConstraint("ck_journal_entry_score", "session_score IS NULL OR session_score BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_journal_entry_label", "char_length(retained_target_label) BETWEEN 1 AND 256");
            table.HasCheckConstraint("ck_journal_entry_ids", "origin_storefront_id <> '00000000-0000-0000-0000-000000000000'::uuid AND (product_id IS NULL OR product_id <> '00000000-0000-0000-0000-000000000000'::uuid) AND (release_id IS NULL OR release_id <> '00000000-0000-0000-0000-000000000000'::uuid)");
            table.HasCheckConstraint("ck_journal_entry_time", "(time_precision = 1 AND local_time_iso IS NULL AND time_zone IS NULL AND utc_offset_minutes IS NULL) OR (time_precision = 2 AND local_time_iso IS NOT NULL AND utc_offset_minutes IS NOT NULL AND local_time_iso ~ '^([01][0-9]|2[0-3]):[0-5][0-9]:[0-5][0-9][.][0-9]{7}$' AND time_zone IS NOT NULL AND char_length(time_zone) BETWEEN 1 AND 128 AND utc_offset_minutes BETWEEN -1440 AND 1440)");
        });
        builder.Property(row => row.AccountId).HasColumnName("account_id");
        builder.Property(row => row.OriginStorefrontId).HasColumnName("origin_storefront_id");
        builder.Property(row => row.ProductId).HasColumnName("product_id");
        builder.Property(row => row.UnknownReferenceId).HasColumnName("unknown_reference_id");
        builder.Property(row => row.ReleaseId).HasColumnName("release_id");
        builder.Property(row => row.RetainedTargetLabel).HasColumnName("retained_target_label").HasColumnType("text").IsRequired();
        builder.Property(row => row.OccurredDate).HasColumnName("occurred_date").HasColumnType("date");
        builder.Property(row => row.TimePrecision).HasColumnName("time_precision");
        builder.Property(row => row.LocalTimeIso).HasColumnName("local_time_iso").HasColumnType("text");
        builder.Property(row => row.TimeZone).HasColumnName("time_zone").HasColumnType("text");
        builder.Property(row => row.UtcOffsetMinutes).HasColumnName("utc_offset_minutes");
        builder.Property(row => row.SessionScore).HasColumnName("session_score");
        builder.Property(row => row.CurrentRevision).HasColumnName("current_revision").IsConcurrencyToken();
        builder.Property(row => row.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(row => row.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.HasAlternateKey(row => new { row.AccountId, row.Id });
        builder.HasOne<CustomerAccountEntity>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExperienceUnknownReferenceEntity>().WithMany().HasForeignKey(row => new { row.AccountId, row.UnknownReferenceId })
            .HasPrincipalKey(row => new { row.AccountId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(row => row.Revisions).WithOne().HasForeignKey(row => new { row.AccountId, row.EntryId })
            .HasPrincipalKey(row => new { row.AccountId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(row => row.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(row => new { row.AccountId, row.OccurredDate, row.Id }).IsDescending(false, true, true)
            .HasFilter("is_deleted = false").HasDatabaseName("ix_journal_owner_date_id");
        builder.HasIndex(row => new { row.AccountId, row.ProductId, row.OccurredDate, row.Id }).IsDescending(false, false, true, true)
            .HasFilter("is_deleted = false AND product_id IS NOT NULL").HasDatabaseName("ix_journal_owner_product_date_id");
    }
}
