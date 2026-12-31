using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record ListAdminStorefrontMembershipsQuery(
    Guid AccountId,
    Guid? StorefrontId,
    StorefrontMembershipStatus? Status,
    bool IncludeDeleted,
    int Page,
    int PageSize) : IRequest<ListAccountStorefrontMembershipsResponse>;
