using System.Text.Json;
using DKH.CustomerService.Contracts.Customer.Api.CustomerAccountAdmin.v1;
using Google.Protobuf;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class ExportAdminCustomerAccountQueryHandler(IAppDbContext dbContext)
    : IRequestHandler<ExportAdminCustomerAccountQuery, ExportCustomerAccountResponse>
{
    public async Task<ExportCustomerAccountResponse> Handle(
        ExportAdminCustomerAccountQuery request,
        CancellationToken cancellationToken)
    {
        var format = string.IsNullOrWhiteSpace(request.Format)
            ? "json"
            : request.Format.Trim().ToLowerInvariant();
        if (format != "json")
        {
            throw new ArgumentException("Only json export is supported.", nameof(request));
        }

        var account = await CustomerAccountAdminSupport.RequireAccountAsync(
            dbContext,
            request.AccountId,
            includeDeleted: false,
            tracking: false,
            cancellationToken);
        var membershipRows = await dbContext.StorefrontMemberships
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(membership => membership.CustomerAccountId == account.Id)
            .OrderBy(membership => membership.StorefrontId)
            .ThenBy(membership => membership.Id)
            .Select(item => new
            {
                item.Id,
                item.StorefrontId,
                item.Status,
                item.FirstAuthenticatedAt,
                item.LastAuthenticatedAt,
                item.LastActivityAt,
            })
            .ToListAsync(cancellationToken);
        var memberships = new MembershipExportDocument[membershipRows.Count];
        for (var i = 0; i < membershipRows.Count; i++)
        {
            var item = membershipRows[i];
            memberships[i] = new MembershipExportDocument(
                item.Id,
                item.StorefrontId,
                item.Status.ToString(),
                item.FirstAuthenticatedAt,
                item.LastAuthenticatedAt,
                item.LastActivityAt);
        }

        var providers = await dbContext.LinkedCustomerIdentities
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(identity => identity.CustomerAccountId == account.Id)
            .OrderBy(identity => identity.ProviderKind)
            .ThenBy(identity => identity.Id)
            .Select(item => new ProviderExportDocument(
                item.ProviderKind,
                item.LinkedAt,
                item.VerifiedAt))
            .ToListAsync(cancellationToken);
        var document = new CustomerAccountExportDocument(
            account.Id,
            account.VerifiedEmail,
            account.EmailVerifiedAt,
            account.FirstName,
            account.LastName,
            account.PreferredLocale,
            account.Status.ToString(),
            memberships,
            providers);

        return new ExportCustomerAccountResponse
        {
            Data = ByteString.CopyFrom(JsonSerializer.SerializeToUtf8Bytes(document)),
            ContentType = "application/json",
            FileName = $"customer-account-{account.Id:N}.json",
        };
    }

    private sealed record CustomerAccountExportDocument(
        Guid AccountId,
        string VerifiedEmail,
        DateTime EmailVerifiedAt,
        string? FirstName,
        string? LastName,
        string PreferredLocale,
        string Status,
        IReadOnlyList<MembershipExportDocument> Memberships,
        IReadOnlyList<ProviderExportDocument> LinkedProviders);

    private sealed record MembershipExportDocument(
        Guid MembershipId,
        Guid StorefrontId,
        string Status,
        DateTime FirstAuthenticatedAt,
        DateTime LastAuthenticatedAt,
        DateTime LastActivityAt);

    private sealed record ProviderExportDocument(
        string ProviderKind,
        DateTime LinkedAt,
        DateTime VerifiedAt);
}
