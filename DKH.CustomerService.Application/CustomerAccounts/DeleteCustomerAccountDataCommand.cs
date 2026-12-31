namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record DeleteCustomerAccountDataCommand(CustomerAccountIdentity Identity)
    : IRequest;
