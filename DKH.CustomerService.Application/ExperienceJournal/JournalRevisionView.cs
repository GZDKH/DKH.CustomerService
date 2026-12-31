namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record JournalRevisionView(Guid EntryId, long Revision, DateTime CreatedAtUtc, bool IsDeleted,
    string CanonicalPayload, string PayloadHash, Guid ProfileSnapshotId, string CanonicalSchema, string SchemaHash);
