using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;

namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record SetAdminStorefrontMembershipStatusCommand(
    Guid MembershipId,
    StorefrontMembershipStatus Status) : IRequest<AdminStorefrontMembershipModel>;
