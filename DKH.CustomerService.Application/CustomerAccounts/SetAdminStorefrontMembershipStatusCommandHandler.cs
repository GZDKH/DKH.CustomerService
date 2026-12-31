using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;
using ContractMembershipStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.StorefrontMembershipStatus;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class SetAdminStorefrontMembershipStatusCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<SetAdminStorefrontMembershipStatusCommand, AdminStorefrontMembershipModel>
{
    public async Task<AdminStorefrontMembershipModel> Handle(
        SetAdminStorefrontMembershipStatusCommand request,
        CancellationToken cancellationToken)
    {
        var membership = await dbContext.StorefrontMemberships
            .SingleOrDefaultAsync(candidate => candidate.Id == request.MembershipId, cancellationToken)
            ?? throw new CustomerAccountNotFoundException("Storefront membership was not found.");
        switch (request.Status)
        {
            case ContractMembershipStatus.Active:
                membership.Activate();
                break;
            case ContractMembershipStatus.Blocked:
                membership.Block();
                break;
            case ContractMembershipStatus.Revoked:
                membership.Revoke();
                break;
            default:
                throw new ArgumentException(
                    "Only active, blocked, or revoked are valid administrative membership statuses.",
                    nameof(request));
        }

        var account = await CustomerAccountAdminSupport.RequireAccountAsync(
            dbContext,
            membership.CustomerAccountId,
            includeDeleted: false,
            tracking: false,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        var identities = await dbContext.LinkedCustomerIdentities
            .AsNoTracking()
            .Where(identity => identity.CustomerAccountId == account.Id)
            .ToListAsync(cancellationToken);
        return membership.ToAdminContractModel(account, identities);
    }
}
