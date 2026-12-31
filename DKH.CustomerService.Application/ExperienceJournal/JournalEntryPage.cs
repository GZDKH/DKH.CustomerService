namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record JournalEntryPage(IReadOnlyList<JournalEntrySummary> Items, JournalEntryCursor? NextCursor);
