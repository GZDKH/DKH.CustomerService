using DKH.CustomerService.Application.CustomerAccounts;
using DKH.CustomerService.Domain.Entities.CustomerAccount;
using Microsoft.Extensions.Configuration;

namespace DKH.CustomerService.Application.NotificationRecipients;

/// <summary>Preserves the original caller identity normalization and configured issuer alias without changing admission policy.</summary>
public static class NotificationRecipientIdentity
{
    public static CustomerAccountIdentity Resolve(string originalIssuer, string originalSubject, IConfiguration configuration)
    {
        var issuer = CustomerAccountEntity.NormalizeIdentityIssuer(originalIssuer);
        var external = configuration["Platform:Auth:Keycloak:ExternalAuthServerUrl"];
        var server = configuration["Platform:Auth:Keycloak:AuthServerUrl"];
        var realm = configuration["Platform:Auth:Keycloak:Realm"];
        if (!string.IsNullOrWhiteSpace(external) && !string.IsNullOrWhiteSpace(server) && !string.IsNullOrWhiteSpace(realm) &&
            issuer == CustomerAccountEntity.NormalizeIdentityIssuer($"{external.TrimEnd('/')}/realms/{realm.Trim('/')}"))
        {
            issuer = CustomerAccountEntity.NormalizeIdentityIssuer($"{server.TrimEnd('/')}/realms/{realm.Trim('/')}");
        }

        return new CustomerAccountIdentity(issuer, CustomerAccountEntity.NormalizeIdentitySubject(originalSubject));
    }
}
