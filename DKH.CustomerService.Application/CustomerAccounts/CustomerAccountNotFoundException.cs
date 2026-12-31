namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed class CustomerAccountNotFoundException(string message) : Exception(message);
