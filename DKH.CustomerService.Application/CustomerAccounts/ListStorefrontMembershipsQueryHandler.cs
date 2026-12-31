using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ListStorefrontMembershipsQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ListStorefrontMembershipsQuery, ListStorefrontMembershipsResponse>
{
    public async Task<ListStorefrontMembershipsResponse> Handle(
        ListStorefrontMembershipsQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        var (page, pageSize, skip) = CustomerAccountPagination.Normalize(request.Page, request.PageSize);
        var baseQuery = dbContext.StorefrontMemberships
            .AsNoTracking()
            .Where(membership => membership.CustomerAccountId == account.Id);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var response = new ListStorefrontMembershipsResponse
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
            .OrderByDescending(membership => membership.LastActivityAt)
            .ThenBy(membership => membership.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        response.Items.AddRange(items.Select(membership => membership.ToContractModel()));
        return response;
    }
}
