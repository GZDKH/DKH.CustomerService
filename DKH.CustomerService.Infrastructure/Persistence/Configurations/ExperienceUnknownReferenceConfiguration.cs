using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceUnknownReferenceConfiguration : IEntityTypeConfiguration<ExperienceUnknownReferenceEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceUnknownReferenceEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_unknown_references", table =>
        {
            table.HasCheckConstraint("ck_journal_unknown_label", "char_length(owner_label) BETWEEN 1 AND 256 AND char_length(btrim(owner_label)) > 0");
            table.HasCheckConstraint("ck_journal_unknown_producer", "producer_label IS NULL OR char_length(producer_label) <= 256");
        });
        builder.Property(row => row.AccountId).HasColumnName("account_id");
        builder.Property(row => row.OwnerLabel).HasColumnName("owner_label").HasColumnType("text").IsRequired();
        builder.Property(row => row.ProducerLabel).HasColumnName("producer_label").HasColumnType("text");
        builder.HasAlternateKey(row => new { row.AccountId, row.Id });
        builder.HasOne<CustomerAccountEntity>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
