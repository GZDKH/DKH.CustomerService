using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class GetCustomerAccountQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<GetCustomerAccountQuery, CustomerAccountModel>
{
    public async Task<CustomerAccountModel> Handle(
        GetCustomerAccountQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        return account.ToContractModel();
    }
}
