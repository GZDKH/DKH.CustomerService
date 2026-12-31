namespace DKH.CustomerService.Application.CustomerAccounts;

internal static class CustomerAccountPagination
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;
    private const int MaximumPage = 1_000_000;

    public static (int Page, int PageSize, long Skip) Normalize(int requestedPage, int requestedPageSize)
    {
        var page = Math.Clamp(requestedPage <= 0 ? 1 : requestedPage, 1, MaximumPage);
        var pageSize = Math.Clamp(
            requestedPageSize <= 0 ? DefaultPageSize : requestedPageSize,
            1,
            MaximumPageSize);
        return (page, pageSize, (long)(page - 1) * pageSize);
    }
}
