using DKH.CustomerService.Application.Mappers;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;
using DKH.CustomerService.Domain.Entities.CustomerAccount;
using DKH.CustomerService.Domain.Enums;
using ContractAccountStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.CustomerAccountStatus;
using ContractMembershipStatus = DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1.StorefrontMembershipStatus;

namespace DKH.CustomerService.Application.CustomerAccounts;

internal static class CustomerAccountAdminSupport
{
    public static IQueryable<CustomerAccountEntity> Accounts(
        IAppDbContext dbContext,
        bool includeDeleted)
        => includeDeleted
            ? dbContext.CustomerAccounts.IgnoreQueryFilters()
            : dbContext.CustomerAccounts;

    public static async Task<CustomerAccountEntity> RequireAccountAsync(
        IAppDbContext dbContext,
        Guid accountId,
        bool includeDeleted,
        bool tracking,
        CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException("Customer account id must not be empty.", nameof(accountId));
        }

        var query = Accounts(dbContext, includeDeleted);
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken)
               ?? throw new CustomerAccountNotFoundException("Customer account was not found.");
    }

    public static async Task<IReadOnlyList<AdminCustomerAccountModel>> BuildAccountModelsAsync(
        IAppDbContext dbContext,
        List<CustomerAccountEntity> accounts,
        CancellationToken cancellationToken)
    {
        if (accounts.Count == 0)
        {
            return [];
        }

        var accountIds = new Guid[accounts.Count];
        var subjects = new string[accounts.Count];
        for (var i = 0; i < accounts.Count; i++)
        {
            accountIds[i] = accounts[i].Id;
            subjects[i] = accounts[i].IdentitySubject;
        }

        var membershipCounts = await dbContext.StorefrontMemberships
            .AsNoTracking()
            .Where(membership => accountIds.Contains(membership.CustomerAccountId))
            .GroupBy(membership => membership.CustomerAccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Count = group.Count(),
            })
            .ToDictionaryAsync(item => item.AccountId, item => item.Count, cancellationToken);
        var identities = await dbContext.LinkedCustomerIdentities
            .AsNoTracking()
            .Where(identity => accountIds.Contains(identity.CustomerAccountId))
            .OrderBy(identity => identity.ProviderKind)
            .ThenBy(identity => identity.Id)
            .ToListAsync(cancellationToken);
        var identitiesByAccount = identities
            .ToLookup(identity => identity.CustomerAccountId);
        var ambiguousSubjects = await dbContext.CustomerProfiles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(profile =>
                subjects.Contains(profile.UserId) &&
                profile.AccountReconciliationStatus == CustomerAccountReconciliationStatusType.Quarantined)
            .Select(profile => profile.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var ambiguousSubjectSet = ambiguousSubjects.ToHashSet(StringComparer.Ordinal);

        var result = new AdminCustomerAccountModel[accounts.Count];
        for (var i = 0; i < accounts.Count; i++)
        {
            var account = accounts[i];
            result[i] = account.ToAdminContractModel(
                membershipCounts.GetValueOrDefault(account.Id),
                identitiesByAccount[account.Id],
                ambiguousSubjectSet.Contains(account.IdentitySubject));
        }

        return result;
    }

    public static CustomerAccountStatusType ToDomainStatus(ContractAccountStatus status)
        => status switch
        {
            ContractAccountStatus.Active => CustomerAccountStatusType.Active,
            ContractAccountStatus.Blocked => CustomerAccountStatusType.Blocked,
            ContractAccountStatus.DeletionPending => CustomerAccountStatusType.DeletionPending,
            _ => throw new ArgumentException("A concrete customer account status is required.", nameof(status)),
        };

    public static StorefrontMembershipStatusType ToDomainStatus(ContractMembershipStatus status)
        => status switch
        {
            ContractMembershipStatus.Active => StorefrontMembershipStatusType.Active,
            ContractMembershipStatus.Blocked => StorefrontMembershipStatusType.Blocked,
            ContractMembershipStatus.Revoked => StorefrontMembershipStatusType.Revoked,
            _ => throw new ArgumentException("A concrete storefront membership status is required.", nameof(status)),
        };
}
