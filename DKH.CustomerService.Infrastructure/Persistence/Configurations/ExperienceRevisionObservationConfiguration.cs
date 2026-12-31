using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Entities.ExperienceJournal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

public sealed class ExperienceRevisionObservationConfiguration : IEntityTypeConfiguration<ExperienceRevisionObservationEntity>
{
    public void Configure(EntityTypeBuilder<ExperienceRevisionObservationEntity> builder)
    {
        ExperienceJournalMapping.Audits(builder);
        builder.ToTable("journal_experience_observations", table =>
        {
            table.HasCheckConstraint("ck_journal_observation_shape", "role IN (1,2) AND num_nonnulls(text_value, decimal_value, integer_value, boolean_value) = 1 AND ((value_type = 1 AND text_value IS NOT NULL) OR (value_type = 2 AND decimal_value IS NOT NULL) OR (value_type = 3 AND integer_value IS NOT NULL) OR (value_type = 4 AND boolean_value IS NOT NULL))");
            table.HasCheckConstraint("ck_journal_observation_limits", "(text_value IS NULL OR char_length(text_value) <= 2000) AND (unit_code IS NULL OR char_length(unit_code) <= 32)");
            table.HasCheckConstraint("ck_journal_observation_decimal", "decimal_value IS NULL OR (decimal_value BETWEEN -999999999999.999999 AND 999999999999.999999 AND decimal_value = round(decimal_value, 6))");
            table.HasCheckConstraint("ck_journal_observation_row", "(row_id IS NULL AND row_ordinal IS NULL) OR (row_id IS NOT NULL AND row_ordinal IS NOT NULL AND row_ordinal BETWEEN 1 AND 12)");
            table.HasCheckConstraint("ck_journal_observation_ids", "definition_id <> '00000000-0000-0000-0000-000000000000'::uuid AND (row_id IS NULL OR row_id <> '00000000-0000-0000-0000-000000000000'::uuid) AND (option_id IS NULL OR option_id <> '00000000-0000-0000-0000-000000000000'::uuid)");
        });
        builder.Property(row => row.AccountId).HasColumnName("account_id");
        builder.Property(row => row.RevisionId).HasColumnName("revision_id");
        builder.Property(row => row.DefinitionId).HasColumnName("definition_id");
        builder.Property(row => row.Role).HasColumnName("role");
        builder.Property(row => row.ValueType).HasColumnName("value_type");
        builder.Property(row => row.TextValue).HasColumnName("text_value").HasColumnType("text");
        // Unconstrained numeric plus representability CHECK rejects excess fractional precision before any typmod rounding.
        builder.Property(row => row.DecimalValue).HasColumnName("decimal_value").HasColumnType("numeric");
        builder.Property(row => row.IntegerValue).HasColumnName("integer_value");
        builder.Property(row => row.BooleanValue).HasColumnName("boolean_value");
        builder.Property(row => row.UnitCode).HasColumnName("unit_code").HasColumnType("text");
        builder.Property(row => row.RowId).HasColumnName("row_id");
        builder.Property(row => row.RowOrdinal).HasColumnName("row_ordinal");
        builder.Property(row => row.OptionId).HasColumnName("option_id");
        builder.HasOne<CustomerAccountEntity>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(row => new { row.RevisionId, row.DefinitionId, row.Role, row.RowId }).IsUnique()
            .HasFilter("row_id IS NOT NULL").HasDatabaseName("ux_journal_observation_row");
        builder.HasIndex(row => new { row.RevisionId, row.DefinitionId, row.Role }).IsUnique()
            .HasFilter("row_id IS NULL").HasDatabaseName("ux_journal_observation_null_row");
    }
}
