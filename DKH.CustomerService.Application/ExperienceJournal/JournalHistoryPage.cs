namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record JournalHistoryPage(IReadOnlyList<JournalRevisionView> Items, long? NextBeforeRevision);
