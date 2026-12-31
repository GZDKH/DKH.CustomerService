namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class CustomerAccountConflictException(string message) : Exception(message);
