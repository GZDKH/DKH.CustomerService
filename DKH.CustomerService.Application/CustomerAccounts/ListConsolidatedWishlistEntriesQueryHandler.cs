using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ListConsolidatedWishlistEntriesQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ListConsolidatedWishlistEntriesQuery, ListConsolidatedWishlistEntriesResponse>
{
    public async Task<ListConsolidatedWishlistEntriesResponse> Handle(
        ListConsolidatedWishlistEntriesQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        var (page, pageSize, skip) = CustomerAccountPagination.Normalize(request.Page, request.PageSize);
        var baseQuery =
            from item in dbContext.WishlistItems.AsNoTracking()
            join profile in dbContext.CustomerProfiles.AsNoTracking() on item.CustomerId equals profile.Id
            where profile.CustomerAccountId == account.Id
            select new { Item = item, profile.StorefrontId };
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var response = new ListConsolidatedWishlistEntriesResponse
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };

        if (totalCount == 0 || skip >= totalCount)
        {
            return response;
        }

        var items = await baseQuery
            .OrderByDescending(projection => projection.Item.AddedAt)
            .ThenBy(projection => projection.Item.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        response.Items.AddRange(items.Select(item =>
            item.Item.ToConsolidatedContractModel(item.StorefrontId)));
        return response;
    }
}
