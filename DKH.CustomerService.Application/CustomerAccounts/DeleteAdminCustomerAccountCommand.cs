namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record DeleteAdminCustomerAccountCommand(Guid AccountId) : IRequest;
