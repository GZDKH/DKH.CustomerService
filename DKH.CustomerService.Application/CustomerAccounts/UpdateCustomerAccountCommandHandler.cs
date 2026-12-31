using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class UpdateCustomerAccountCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<UpdateCustomerAccountCommand, CustomerAccountModel>
{
    public async Task<CustomerAccountModel> Handle(
        UpdateCustomerAccountCommand request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        EnsureCustomerAccountCommandHandler.EnsureAccountCanAuthenticate(account);

        account.UpdateProfile(
            request.FirstName ?? account.FirstName,
            request.LastName ?? account.LastName,
            request.PreferredLocale ?? account.PreferredLocale);
        await dbContext.SaveChangesAsync(cancellationToken);
        return account.ToContractModel();
    }
}
