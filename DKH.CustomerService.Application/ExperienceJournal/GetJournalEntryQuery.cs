using DKH.CustomerService.Application.CustomerAccounts;

namespace DKH.CustomerService.Application.ExperienceJournal;

// A saved mutation's EntryId+Revision selects that immutable body, after current
// destination readability is checked. Omission retains the ordinary current read.
public sealed record GetJournalEntryQuery(CustomerAccountIdentity Identity, Guid EntryId, long? Revision = null) : IRequest<JournalRevisionView>;
