using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;
using DKH.CustomerService.Domain.Entities.StorefrontMembership;
using ContractMembershipStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.StorefrontMembershipStatus;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ListAdminStorefrontMembershipsQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ListAdminStorefrontMembershipsQuery, ListAccountStorefrontMembershipsResponse>
{
    public async Task<ListAccountStorefrontMembershipsResponse> Handle(
        ListAdminStorefrontMembershipsQuery request,
        CancellationToken cancellationToken)
    {
        var account = await CustomerAccountAdminSupport.RequireAccountAsync(
            dbContext,
            request.AccountId,
            request.IncludeDeleted,
            tracking: false,
            cancellationToken);
        var (page, pageSize, skip) = CustomerAccountPagination.Normalize(request.Page, request.PageSize);
        IQueryable<StorefrontMembershipEntity> query = request.IncludeDeleted
            ? dbContext.StorefrontMemberships.IgnoreQueryFilters()
            : dbContext.StorefrontMemberships;
        query = query.AsNoTracking().Where(membership => membership.CustomerAccountId == account.Id);

        if (request.StorefrontId.HasValue)
        {
            query = query.Where(membership => membership.StorefrontId == request.StorefrontId.Value);
        }

        if (request.Status is { } status && status != ContractMembershipStatus.Unspecified)
        {
            var domainStatus = CustomerAccountAdminSupport.ToDomainStatus(status);
            query = query.Where(membership => membership.Status == domainStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var response = new ListAccountStorefrontMembershipsResponse
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };

        if (totalCount == 0 || skip >= totalCount)
        {
            return response;
        }

        var memberships = await query
            .OrderByDescending(membership => membership.LastActivityAt)
            .ThenBy(membership => membership.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        if (memberships.Count == 0)
        {
            return response;
        }

        var identities = await dbContext.LinkedCustomerIdentities
            .AsNoTracking()
            .Where(identity => identity.CustomerAccountId == account.Id)
            .OrderBy(identity => identity.ProviderKind)
            .ThenBy(identity => identity.Id)
            .ToListAsync(cancellationToken);

        response.Items.AddRange(memberships.Select(membership =>
            membership.ToAdminContractModel(account, identities)));
        return response;
    }
}
