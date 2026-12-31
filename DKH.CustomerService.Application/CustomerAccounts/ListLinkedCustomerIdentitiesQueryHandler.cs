using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ListLinkedCustomerIdentitiesQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ListLinkedCustomerIdentitiesQuery, ListLinkedCustomerIdentitiesResponse>
{
    public async Task<ListLinkedCustomerIdentitiesResponse> Handle(
        ListLinkedCustomerIdentitiesQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountHandlerSupport.RequireAccountAsync(
            dbContext,
            request.Identity,
            includeLinkedIdentities: false,
            cancellationToken);
        var (page, pageSize, skip) = CustomerAccountPagination.Normalize(request.Page, request.PageSize);
        var baseQuery = dbContext.LinkedCustomerIdentities
            .AsNoTracking()
            .Where(identity => identity.CustomerAccountId == account.Id);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var response = new ListLinkedCustomerIdentitiesResponse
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
            .OrderByDescending(identity => identity.LinkedAt)
            .ThenBy(identity => identity.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        response.Items.AddRange(items.Select(identity => identity.ToContractModel()));
        return response;
    }
}
