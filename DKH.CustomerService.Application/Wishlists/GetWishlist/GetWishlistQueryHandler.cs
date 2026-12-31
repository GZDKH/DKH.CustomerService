using DKH.CustomerService.Application.Common;
using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Api.WishlistManagement.v1;
using DKH.CustomerService.Contracts.Customer.Models.WishlistItem.v1;

namespace DKH.CustomerService.Application.Wishlists.GetWishlist;

public class GetWishlistQueryHandler(ICustomerRepository repository, IAppDbContext dbContext)
    : IRequestHandler<GetWishlistQuery, GetWishlistResponse>
{
    public async Task<GetWishlistResponse> Handle(GetWishlistQuery request, CancellationToken cancellationToken)
    {
        var profile = await repository.GetByUserIdAsync(
            request.StorefrontId,
            request.UserId,
            cancellationToken);

        if (profile is null)
        {
            return new GetWishlistResponse
            {
                Wishlist = new WishlistModel
                {
                    Pagination = PaginationHelper.CreateMetadata(0, 1, 10),
                },
            };
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var baseQuery = dbContext.WishlistItems
            .AsNoTracking()
            .Where(w => w.CustomerId == profile.Id);

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var wishlist = new WishlistModel
        {
            Pagination = PaginationHelper.CreateMetadata(totalCount, page, pageSize),
        };

        var skip = (long)(page - 1) * pageSize;
        if (totalCount == 0 || skip >= totalCount)
        {
            return new GetWishlistResponse
            {
                Wishlist = wishlist,
            };
        }

        var items = await baseQuery
            .OrderByDescending(w => w.AddedAt)
            .ThenBy(w => w.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        wishlist.Items.AddRange(items.Select(i => i.ToContractModel()));

        return new GetWishlistResponse
        {
            Wishlist = wishlist,
        };
    }
}
