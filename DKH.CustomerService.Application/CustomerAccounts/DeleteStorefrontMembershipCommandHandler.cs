using System.Diagnostics;
using DKH.CustomerService.Application.Observability;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class DeleteStorefrontMembershipCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<DeleteStorefrontMembershipCommand>
{
    public async Task Handle(DeleteStorefrontMembershipCommand request, CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        var membership = await dbContext.StorefrontMemberships
            .SingleOrDefaultAsync(
                candidate => candidate.CustomerAccountId == account.Id &&
                             candidate.StorefrontId == request.StorefrontId,
                cancellationToken)
            ?? throw new CustomerAccountNotFoundException("Storefront membership was not found.");

        if (membership.LegacyCustomerProfileId.HasValue)
        {
            var profile = await dbContext.CustomerProfiles
                .IgnoreQueryFilters()
                .Include(candidate => candidate.Addresses)
                .Include(candidate => candidate.WishlistItems)
                .Include(candidate => candidate.ExternalIdentities)
                .AsSplitQuery()
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == membership.LegacyCustomerProfileId.Value,
                    cancellationToken);
            profile?.Anonymize();
        }

        membership.RevokeAndDelete();
        await dbContext.SaveChangesAsync(cancellationToken);
        CustomerAccountMetrics.RecordMembership(
            StorefrontMembershipOutcome.Revoked,
            request.StorefrontId,
            Stopwatch.GetElapsedTime(startedAt));
    }
}
