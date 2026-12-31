namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record JournalEntryCursor(DateOnly OccurredDate, Guid EntryId);
