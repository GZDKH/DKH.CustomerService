using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record SetAdminCustomerAccountStatusCommand(
    Guid AccountId,
    CustomerAccountStatus Status) : IRequest<AdminCustomerAccountModel>;
