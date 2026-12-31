namespace DKH.CustomerService.Application.CustomerAccounts;

public sealed record VerifiedCustomerAccountIdentity(
    string Issuer,
    string Subject,
    string VerifiedEmail,
    DateTime EmailVerifiedAt,
    string? FirstName,
    string? LastName,
    string PreferredLocale);
