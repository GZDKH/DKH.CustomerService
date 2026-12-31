using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class GetAdminCustomerAccountQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<GetAdminCustomerAccountQuery, AdminCustomerAccountModel>
{
    public async Task<AdminCustomerAccountModel> Handle(
        GetAdminCustomerAccountQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountAdminSupport.RequireAccountAsync(
            dbContext,
            request.AccountId,
            request.IncludeDeleted,
            tracking: false,
            cancellationToken);
        return (await CustomerAccountAdminSupport.BuildAccountModelsAsync(
            dbContext,
            [account],
            cancellationToken))[0];
    }
}
