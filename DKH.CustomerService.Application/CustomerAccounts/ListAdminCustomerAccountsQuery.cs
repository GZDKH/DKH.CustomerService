using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record ListAdminCustomerAccountsQuery(
    string? Query,
    CustomerAccountStatus? Status,
    bool IncludeDeleted,
    int Page,
    int PageSize) : IRequest<ListCustomerAccountsResponse>;
