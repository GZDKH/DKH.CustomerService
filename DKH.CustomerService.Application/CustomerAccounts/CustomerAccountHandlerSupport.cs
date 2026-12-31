using DKH.CustomerService.Domain.Entities.CustomerAccount;

namespace DKH.CustomerService.Application.CustomerAccounts;

internal static class CustomerAccountHandlerSupport
{
    public static async Task<CustomerAccountEntity> RequireAccountAsync(
        IAppDbContext dbContext,
        CustomerAccountIdentity identity,
        bool includeLinkedIdentities,
        CancellationToken cancellationToken)
    {
        var issuer = CustomerAccountEntity.NormalizeIdentityIssuer(identity.Issuer);
        var subject = CustomerAccountEntity.NormalizeIdentitySubject(identity.Subject);
        IQueryable<CustomerAccountEntity> query = dbContext.CustomerAccounts;
        if (includeLinkedIdentities)
        {
            query = query.Include(account => account.LinkedIdentities);
        }

        var account = await query.SingleOrDefaultAsync(
                          account => account.IdentityIssuer == issuer && account.IdentitySubject == subject,
                          cancellationToken)
                      ?? throw new CustomerAccountNotFoundException("Customer account was not found.");
        EnsureCustomerAccountCommandHandler.EnsureAccountCanAuthenticate(account);
        return account;
    }
}
