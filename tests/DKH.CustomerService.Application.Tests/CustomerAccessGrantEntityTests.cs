using DKH.CustomerService.Domain.Authorization;
using DKH.Platform.Authorization.ResourceAccess;
using Xunit;

namespace DKH.CustomerService.Application.Tests;

public sealed class CustomerAccessGrantEntityTests
{
    [Theory]
    [InlineData("customer")]
    [InlineData("storefront")]
    public void Managed_resource_types_are_accepted(string resourceType)
    {
        _ = CreateGrant(resourceType);
    }

    [Theory]
    [InlineData("Customer")]
    [InlineData("STOREFRONT")]
    [InlineData("warehouse")]
    public void Other_resource_types_and_casing_are_rejected(string resourceType)
    {
        Assert.Throws<ArgumentException>(nameof(resourceType), () => CreateGrant(resourceType));
    }

    private static CustomerAccessGrantEntity CreateGrant(string resourceType) => new(
        Guid.NewGuid(), resourceType, Guid.NewGuid(), ResourceAccessSubjectType.User,
        Guid.NewGuid().ToString(), ResourceAccessPermissions.Read, expiresAt: null, grantReason: null);
}
