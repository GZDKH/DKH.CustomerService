using DKH.CustomerService.Application.CustomerAccounts;

namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed record GetJournalUnknownQuery(CustomerAccountIdentity Identity, Guid ReferenceId) : IRequest<JournalUnknownView>;
