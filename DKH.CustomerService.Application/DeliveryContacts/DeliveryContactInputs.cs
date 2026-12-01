using DKH.CustomerService.Domain.Entities.DeliveryContact;

namespace DKH.CustomerService.Application.DeliveryContacts;

/// <summary>Constructs and validates the existing owner selectors before the request enters the transaction pipeline.</summary>
public static class DeliveryContactInputs
{
    public static DeliveryContactAuthority RequireAuthority(string authority, Guid resourceId, long revision, string digest)
    {
        var result = new DeliveryContactAuthority(authority, resourceId, revision, digest);
        result.Validate();
        return result;
    }

    public static DeliveryContactScope RequireScope(Guid groupId, string allocationPublicRef, Guid planRevisionId,
        long scopeRevision, Guid choiceRevisionId, DeliveryContactAuthority duty)
    {
        var result = new DeliveryContactScope(groupId, allocationPublicRef, planRevisionId, scopeRevision, choiceRevisionId, duty);
        result.Validate();
        return result;
    }
}
