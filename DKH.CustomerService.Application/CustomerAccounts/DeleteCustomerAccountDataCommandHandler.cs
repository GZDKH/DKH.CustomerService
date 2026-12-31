namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class DeleteCustomerAccountDataCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<DeleteCustomerAccountDataCommand>
{
    public async Task Handle(DeleteCustomerAccountDataCommand request, CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: true,
            cancellationToken);
        var memberships = await dbContext.StorefrontMemberships
            .IgnoreQueryFilters()
            .Where(membership => membership.CustomerAccountId == account.Id)
            .ToListAsync(cancellationToken);
        var profileIds = memberships
            .Where(membership => membership.LegacyCustomerProfileId.HasValue)
            .Select(membership => membership.LegacyCustomerProfileId!.Value)
            .ToList();
        var profiles = await dbContext.CustomerProfiles
            .IgnoreQueryFilters()
            .Include(profile => profile.Addresses)
            .Include(profile => profile.WishlistItems)
            .Include(profile => profile.ExternalIdentities)
            .AsSplitQuery()
            .Where(profile => profile.CustomerAccountId == account.Id || profileIds.Contains(profile.Id))
            .ToListAsync(cancellationToken);
        var linkedIdentities = await dbContext.LinkedCustomerIdentities
            .IgnoreQueryFilters()
            .Where(identity => identity.CustomerAccountId == account.Id)
            .ToListAsync(cancellationToken);

        foreach (var profile in profiles)
        {
            profile.Anonymize();
        }

        foreach (var membership in memberships)
        {
            membership.RevokeAndDelete();
        }

        foreach (var linkedIdentity in linkedIdentities)
        {
            linkedIdentity.AnonymizeForAccountDeletion();
        }

        account.AnonymizeForDeletion(DateTime.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
