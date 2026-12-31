using DKH.Platform.Domain.Entities.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DKH.CustomerService.Infrastructure.Persistence.Configurations;

internal static class ExperienceJournalMapping
{
    public static void Audits<T>(EntityTypeBuilder<T> builder) where T : FullAuditedEntityWithKey<Guid>
    {
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("id");
        builder.Property(row => row.IsDeleted).HasColumnName("is_deleted");
        builder.Property("CreationTime").HasColumnName("creation_time");
        builder.Property("CreatorId").HasColumnName("creator_id");
        builder.Property("LastModificationTime").HasColumnName("last_modification_time");
        builder.Property("LastModifierId").HasColumnName("last_modifier_id");
        builder.Property("DeletionTime").HasColumnName("deletion_time");
        builder.Property("DeleterId").HasColumnName("deleter_id");
        builder.HasQueryFilter(row => !row.IsDeleted);
    }
}
