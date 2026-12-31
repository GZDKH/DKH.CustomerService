namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed class ListJournalHistoryQueryHandler(IExperienceJournalStore store) : IRequestHandler<ListJournalHistoryQuery, JournalHistoryPage>
{
    public Task<JournalHistoryPage> Handle(ListJournalHistoryQuery request, CancellationToken cancellationToken)
        => store.HistoryAsync(request, cancellationToken);
}
