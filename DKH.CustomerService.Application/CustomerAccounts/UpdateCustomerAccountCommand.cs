using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record UpdateCustomerAccountCommand(
    CustomerAccountIdentity Identity,
    string? FirstName,
    string? LastName,
    string? PreferredLocale)
    : IRequest<CustomerAccountModel>;
