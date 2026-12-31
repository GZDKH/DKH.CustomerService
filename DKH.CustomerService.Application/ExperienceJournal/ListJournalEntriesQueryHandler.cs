namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed class ListJournalEntriesQueryHandler(IExperienceJournalStore store) : IRequestHandler<ListJournalEntriesQuery, JournalEntryPage>
{
    public Task<JournalEntryPage> Handle(ListJournalEntriesQuery request, CancellationToken cancellationToken)
        => store.ListAsync(request, cancellationToken);
}
