using DKH.CustomerService.Application.Common;
using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.CustomerCrud.v1;
using DKH.CustomerService.Domain.Authorization;
using DKH.CustomerService.Domain.Entities.CustomerProfile;
using DKH.Platform.Authorization.ResourceAccess;
using DKH.Platform.Authorization.ResourceAccess.EntityFrameworkCore.QueryFilters;
using DKH.Platform.Domain.Enums;
using DKH.Platform.EntityFrameworkCore;
using DKH.Platform.Identity;

namespace DKH.CustomerService.Application.Admin.ListCustomers;

public class ListCustomersQueryHandler(ICustomerRepository repository, IAppDbContext dbContext, IPlatformCurrentUser currentUser)
    : IRequestHandler<ListCustomersQuery, ListCustomersResponse>
{
    public async Task<ListCustomersResponse> Handle(ListCustomersQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        if (request.SoftDeleteFilter != PlatformSoftDeleteFilter.ActiveOnly)
        {
            // Use direct dbContext query with soft-delete filter bypass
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

            var totalCount = await baseQuery.CountAsync(cancellationToken);
            var response = new ListCustomersResponse
            {
                Pagination = PaginationHelper.CreateMetadata(totalCount, page, pageSize),
            };

            var skip = (long)(page - 1) * pageSize;
            if (totalCount == 0 || skip >= totalCount)
            {
                return response;
            }

            IOrderedQueryable<CustomerProfileEntity> orderedQuery = (request.SortBy ?? string.Empty).ToUpperInvariant() switch
            {
                "FIRSTNAME" => request.SortDescending
                    ? baseQuery.OrderByDescending(c => c.FirstName)
                    : baseQuery.OrderBy(c => c.FirstName),
                "LASTNAME" => request.SortDescending
                    ? baseQuery.OrderByDescending(c => c.LastName)
                    : baseQuery.OrderBy(c => c.LastName),
                "EMAIL" => request.SortDescending
                    ? baseQuery.OrderByDescending(c => c.Email)
                    : baseQuery.OrderBy(c => c.Email),
                _ => request.SortDescending
                    ? baseQuery.OrderByDescending(c => c.CreationTime)
                    : baseQuery.OrderBy(c => c.CreationTime),
            };

            var items = await orderedQuery
                .ThenBy(c => c.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            response.Customers.AddRange(items.Select(c => c.ToContractModel()));

            return response;
        }
        else
        {
            var (items, totalCount) = await repository.ListAsync(
                request.StorefrontId,
                page,
                pageSize,
                request.SortBy,
                request.SortDescending,
                cancellationToken);

            var response = new ListCustomersResponse
            {
                Pagination = PaginationHelper.CreateMetadata(totalCount, page, pageSize),
            };

            response.Customers.AddRange(items.Select(c => c.ToContractModel()));

            return response;
        }
    }
}
