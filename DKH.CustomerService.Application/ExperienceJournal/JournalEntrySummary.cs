namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record JournalEntrySummary(Guid EntryId, Guid OriginStorefrontId, Guid? ProductId, Guid? ReleaseId,
    Guid? UnknownReferenceId, string RetainedTargetLabel, DateOnly OccurredDate, int? SessionScore, long CurrentRevision);
