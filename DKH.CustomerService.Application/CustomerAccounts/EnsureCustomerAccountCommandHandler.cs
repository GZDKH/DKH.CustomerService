using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;
using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Enums;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class EnsureCustomerAccountCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<EnsureCustomerAccountCommand, CustomerAccountModel>
{
    public async Task<CustomerAccountModel> Handle(
        EnsureCustomerAccountCommand request,
        CancellationToken cancellationToken)
    {
        var issuer = CustomerAccountEntity.NormalizeIdentityIssuer(request.Identity.Issuer);
        var subject = CustomerAccountEntity.NormalizeIdentitySubject(request.Identity.Subject);
        var account = await dbContext.CustomerAccounts
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.IdentityIssuer == issuer && candidate.IdentitySubject == subject,
                cancellationToken);

        if (account is not null)
        {
            EnsureAccountCanAuthenticate(account);
            if (request.Identity.EmailVerifiedAt >= account.EmailVerifiedAt &&
                !string.Equals(account.VerifiedEmail, request.Identity.VerifiedEmail, StringComparison.OrdinalIgnoreCase))
            {
                account.UpdateVerifiedEmail(request.Identity.VerifiedEmail, request.Identity.EmailVerifiedAt);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return account.ToContractModel();
        }

        account = CustomerAccountEntity.Create(
            issuer,
            subject,
            request.Identity.VerifiedEmail,
            request.Identity.FirstName,
            request.Identity.LastName,
            request.Identity.PreferredLocale,
            request.Identity.EmailVerifiedAt);
        dbContext.CustomerAccounts.Add(account);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return account.ToContractModel();
        }
        catch (DbUpdateException)
        {
            dbContext.ClearTrackedChanges();
            account = await dbContext.CustomerAccounts
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    candidate => candidate.IdentityIssuer == issuer && candidate.IdentitySubject == subject,
                    cancellationToken)
                ?? throw new CustomerAccountConflictException("Customer account creation conflicted with another request.");
            EnsureAccountCanAuthenticate(account);
            return account.ToContractModel();
        }
    }

    internal static void EnsureAccountCanAuthenticate(CustomerAccountEntity account)
    {
        if (account.IsDeleted || account.Status == CustomerAccountStatusType.DeletionPending)
        {
            throw new CustomerAccountAccessException("Customer account is pending deletion.");
        }

        if (account.Status == CustomerAccountStatusType.Blocked)
        {
            throw new CustomerAccountAccessException("Customer account is blocked.");
        }
    }
}
