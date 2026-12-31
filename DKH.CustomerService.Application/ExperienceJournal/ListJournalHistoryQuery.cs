using DKH.CustomerService.Application.CustomerAccounts;

namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record ListJournalHistoryQuery(CustomerAccountIdentity Identity, Guid EntryId, int PageSize = 25,
    long? BeforeRevision = null) : IRequest<JournalHistoryPage>;
