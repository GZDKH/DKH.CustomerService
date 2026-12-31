using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record GetAdminCustomerAccountQuery(Guid AccountId, bool IncludeDeleted)
    : IRequest<AdminCustomerAccountModel>;
