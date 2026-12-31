using DKH.CustomerService.Application.Common;
using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.ProductCollection.v1;

namespace DKH.CustomerService.Application.ProductCollection.GetCollection;

public class GetCollectionQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<GetCollectionQuery, ProductCollectionListModel>
{
    public async Task<ProductCollectionListModel> Handle(GetCollectionQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var baseQuery = dbContext.ProductCollectionItems
            .AsNoTracking()
            .Where(p => p.CustomerId == request.CustomerId);

        if (request.StatusFilter.HasValue)
        {
            var domainStatus = ProductCollectionMapper.ToDomain(request.StatusFilter.Value);
            baseQuery = baseQuery.Where(p => p.Status == domainStatus);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var result = new ProductCollectionListModel
        {
            Pagination = PaginationHelper.CreateMetadata(totalCount, page, pageSize),
        };

        var skip = (long)(page - 1) * pageSize;
        if (totalCount == 0 || skip >= totalCount)
        {
            return result;
        }

        var items = await baseQuery
            .Include(p => p.Experience!)
                .ThenInclude(e => e.Observations)
            .Include(p => p.Experience!)
                .ThenInclude(e => e.Tags)
            .AsSplitQuery()
            .OrderByDescending(p => p.AddedAt)
            .ThenBy(p => p.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        result.Items.AddRange(items.Select(i => i.ToProto()));

        return result;
    }
}
