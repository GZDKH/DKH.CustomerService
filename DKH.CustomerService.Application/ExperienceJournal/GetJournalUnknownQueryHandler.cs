namespace DKH.CustomerService.Application.ExperienceJournal;

public sealed class GetJournalUnknownQueryHandler(IExperienceJournalStore store) : IRequestHandler<GetJournalUnknownQuery, JournalUnknownView>
{
    public Task<JournalUnknownView> Handle(GetJournalUnknownQuery request, CancellationToken cancellationToken)
        => store.UnknownAsync(request, cancellationToken);
}
