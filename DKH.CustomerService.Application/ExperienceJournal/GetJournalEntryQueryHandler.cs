namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed class GetJournalEntryQueryHandler(IExperienceJournalStore store) : IRequestHandler<GetJournalEntryQuery, JournalRevisionView>
{
    public Task<JournalRevisionView> Handle(GetJournalEntryQuery request, CancellationToken cancellationToken)
        => store.GetAsync(request, cancellationToken);
}
