using DKH.CustomerService.Application.Common;
using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerCrud.v1;
using DKH.CustomerService.Domain.Authorization;
using DKH.CustomerService.Domain.Entities.CustomerProfile;
using DKH.Platform.Authorization.ResourceAccess;
using DKH.Platform.Authorization.ResourceAccess.EntityFrameworkCore.QueryFilters;
using DKH.Platform.EntityFrameworkCore;
using DKH.Platform.Identity;

namespace DKH.CustomerService.Application.Admin.ListCustomers;

public class ListCustomersQueryHandler(IAppDbContext dbContext, IPlatformCurrentUser currentUser)
    : IRequestHandler<ListCustomersQuery, ListCustomersResponse>
{
    public async Task<ListCustomersResponse> Handle(ListCustomersQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var baseQuery = dbContext.CustomerProfiles
            .AsNoTracking()
            .ApplySoftDeleteFilter(request.SoftDeleteFilter)
            .ApplyResourceAccessFilter<CustomerProfileEntity, CustomerAccessGrantEntity, Guid>(
                (DbContext)dbContext,
                currentUser,
                resourceType: "customer",
                permission: ResourceAccessPermissions.Read,
                resourceIdSelector: c => c.Id,
                scopeMappings: [("storefront", c => c.StorefrontId)]);

        if (request.StorefrontId.HasValue)
        {
            baseQuery = baseQuery.Where(c => c.StorefrontId == request.StorefrontId.Value);
        }

        baseQuery = (request.SortBy ?? string.Empty).ToUpperInvariant() switch
        {
            "FIRSTNAME" => request.SortDescending
                ? baseQuery.OrderByDescending(p => p.FirstName)
                : baseQuery.OrderBy(p => p.FirstName),
            "LASTNAME" => request.SortDescending
                ? baseQuery.OrderByDescending(p => p.LastName)
                : baseQuery.OrderBy(p => p.LastName),
            "EMAIL" => request.SortDescending
                ? baseQuery.OrderByDescending(p => p.Email)
                : baseQuery.OrderBy(p => p.Email),
            _ => request.SortDescending
                ? baseQuery.OrderByDescending(p => p.CreationTime)
                : baseQuery.OrderBy(p => p.CreationTime),
        };

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var response = new ListCustomersResponse
        {
            Pagination = PaginationHelper.CreateMetadata(totalCount, page, pageSize),
        };

        response.Customers.AddRange(items.Select(c => c.ToContractModel()));

        return response;
    }
}
