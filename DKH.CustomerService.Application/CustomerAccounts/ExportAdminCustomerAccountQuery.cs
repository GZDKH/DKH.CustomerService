using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record ExportAdminCustomerAccountQuery(Guid AccountId, string? Format)
    : IRequest<ExportCustomerAccountResponse>;
