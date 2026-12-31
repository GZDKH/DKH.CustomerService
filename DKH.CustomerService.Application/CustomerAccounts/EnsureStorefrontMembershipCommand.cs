using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record EnsureStorefrontMembershipCommand(
    CustomerAccountIdentity Identity,
    Guid StorefrontId,
    DateTime AuthenticatedAt)
    : IRequest<StorefrontMembershipModel>;
