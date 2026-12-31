using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record GetCustomerAccountQuery(CustomerAccountIdentity Identity)
    : IRequest<CustomerAccountModel>;
