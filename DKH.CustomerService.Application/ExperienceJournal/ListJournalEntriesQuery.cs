using DKH.CustomerService.Application.CustomerAccounts;

namespace DKH.CustomerService.Application.ExperienceJournal;

// Owner-internal reads retain the shared transaction boundary so the locked
// lifecycle decision remains valid until the bounded result has been read.
public sealed record ListJournalEntriesQuery(CustomerAccountIdentity Identity, int PageSize = 25,
    JournalEntryCursor? Cursor = null, Guid? ProductId = null) : IRequest<JournalEntryPage>;
