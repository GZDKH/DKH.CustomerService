using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;
using ContractAccountStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.CustomerAccountStatus;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ListAdminCustomerAccountsQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ListAdminCustomerAccountsQuery, ListCustomerAccountsResponse>
{
    public async Task<ListCustomerAccountsResponse> Handle(
        ListAdminCustomerAccountsQuery request,
        CancellationToken cancellationToken)
    {
        var (page, pageSize, skip) = CustomerAccountPagination.Normalize(request.Page, request.PageSize);
        var query = CustomerAccountAdminSupport.Accounts(dbContext, request.IncludeDeleted)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var normalized = request.Query.Trim();
            if (normalized.Length > 256)
            {
                throw new ArgumentException("Search query must not exceed 256 characters.", nameof(request));
            }

            normalized = normalized.ToLowerInvariant();
            // Parameterless ToLower/Contains are intentionally used inside the
            // IQueryable expression: EF translates them to SQL LOWER/LIKE,
            // while StringComparison and CultureInfo overloads are not portable.
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(account =>
                account.VerifiedEmail.ToLower().Contains(normalized) ||
                (account.FirstName != null && account.FirstName.ToLower().Contains(normalized)) ||
                (account.LastName != null && account.LastName.ToLower().Contains(normalized)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (request.Status is { } status && status != ContractAccountStatus.Unspecified)
        {
            var domainStatus = CustomerAccountAdminSupport.ToDomainStatus(status);
            query = query.Where(account => account.Status == domainStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var response = new ListCustomerAccountsResponse
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };

        if (totalCount == 0 || skip >= totalCount)
        {
            return response;
        }

        var accounts = await query
            .OrderByDescending(account => account.CreationTime)
            .ThenBy(account => account.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        if (accounts.Count == 0)
        {
            return response;
        }

        var models = await CustomerAccountAdminSupport.BuildAccountModelsAsync(
            dbContext,
            accounts,
            cancellationToken);

        response.Items.AddRange(models);
        return response;
    }
}
