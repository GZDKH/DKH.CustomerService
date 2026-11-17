using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

/// <summary>Preserves the existing two-command workflow without adding an enclosing transaction or retry.</summary>
public sealed class CustomerStorefrontMembership(IMediator mediator)
{
    public async Task<StorefrontMembershipModel> EnsureAsync(VerifiedCustomerAccountIdentity identity,
        Func<Guid> currentStorefront, CancellationToken cancellationToken)
    {
        await mediator.Send(new EnsureCustomerAccountCommand(identity), cancellationToken);
        return await mediator.Send(new EnsureStorefrontMembershipCommand(
            new CustomerAccountIdentity(identity.Issuer, identity.Subject), currentStorefront(), DateTime.UtcNow), cancellationToken);
    }
}
