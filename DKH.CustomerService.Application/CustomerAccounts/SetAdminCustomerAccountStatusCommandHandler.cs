using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;
using ContractAccountStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.CustomerAccountStatus;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class SetAdminCustomerAccountStatusCommandHandler(IAppDbContext dbContext)
    : IRequestHandler<SetAdminCustomerAccountStatusCommand, AdminCustomerAccountModel>
{
    public async Task<AdminCustomerAccountModel> Handle(
        SetAdminCustomerAccountStatusCommand request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountAdminSupport.RequireAccountAsync(
            dbContext,
            request.AccountId,
            includeDeleted: false,
            tracking: true,
            cancellationToken);
        switch (request.Status)
        {
            case ContractAccountStatus.Active:
                account.Unblock();
                break;
            case ContractAccountStatus.Blocked:
                account.Block();
                break;
            default:
                throw new ArgumentException(
                    "Only active or blocked are valid administrative account statuses.",
                    nameof(request));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await CustomerAccountAdminSupport.BuildAccountModelsAsync(
            dbContext,
            [account],
            cancellationToken))[0];
    }
}
