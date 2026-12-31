using DKH.CustomerService.Contracts.Customer.Api.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record ListConsolidatedWishlistEntriesQuery(
    CustomerAccountIdentity Identity,
    int Page,
    int PageSize)
    : IRequest<ListConsolidatedWishlistEntriesResponse>;
