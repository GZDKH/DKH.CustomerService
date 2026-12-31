namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record DeleteStorefrontMembershipCommand(
    CustomerAccountIdentity Identity,
    Guid StorefrontId)
    : IRequest;
