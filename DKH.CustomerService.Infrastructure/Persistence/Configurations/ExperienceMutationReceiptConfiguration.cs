using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceMutationReceiptConfiguration : IEntityTypeConfiguration<ExperienceMutationReceiptEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceMutationReceiptEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_mutation_receipts", table =>
        {
            table.HasCheckConstraint("ck_journal_receipt_shape", "operation IN (1,2,3,4) AND result_revision > 0 AND request_hash ~ '^[0-9a-f]{64}$' AND expires_at_utc = created_at_utc + interval '24 hours'");
            table.HasCheckConstraint("ck_journal_receipt_key", "idempotency_key <> '00000000-0000-0000-0000-000000000000'::uuid");
        });
        builder.Property(row => row.AccountId).HasColumnName("account_id");
        builder.Property(row => row.Operation).HasColumnName("operation");
        builder.Property(row => row.IdempotencyKey).HasColumnName("idempotency_key");
        builder.Property(row => row.RequestHash).HasColumnName("request_hash").HasColumnType("text").IsRequired();
        builder.Property(row => row.EntryId).HasColumnName("entry_id");
        builder.Property(row => row.ResultRevision).HasColumnName("result_revision");
        builder.Property(row => row.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(row => row.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Ignore(row => row.OriginalResult);
        builder.HasIndex(row => new { row.AccountId, row.Operation, row.IdempotencyKey }).IsUnique().HasDatabaseName("ux_journal_owner_operation_key");
        builder.HasIndex(row => row.ExpiresAtUtc).HasDatabaseName("ix_journal_receipt_expiry");
        builder.HasOne<CustomerAccountEntity>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExperienceRevisionEntity>().WithMany().HasForeignKey(row => new { row.AccountId, row.EntryId, row.ResultRevision })
            .HasPrincipalKey(row => new { row.AccountId, row.EntryId, row.Revision }).OnDelete(DeleteBehavior.Restrict);
    }
}
