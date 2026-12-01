using DKH.CustomerService.Application.CustomerAccounts;
using DKH.CustomerService.Contracts.Customer.Models.CustomerAccount.v1;
using FluentAssertions;
using MediatR;
using NSubstitute;
using Xunit;

namespace DKH.CustomerService.Application.Tests;

public sealed class CustomerStorefrontMembershipTests
{
    private static readonly VerifiedCustomerAccountIdentity Identity = new(
        "https://identity.fixture.invalid/realms/customer", "opaque-fixture-subject", "fixture@example.invalid",
        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Fixture", "Customer", "en");

    [Fact]
    public async Task AccountCompletionPrecedesScopeResolutionAndTheOriginalMembershipDispatchAsync()
    {
        var mediator = Substitute.For<IMediator>();
        using var lifetime = new CancellationTokenSource();
        var token = lifetime.Token;
        var order = new List<string>();
        var account = new TaskCompletionSource<CustomerAccountModel>(TaskCreationOptions.RunContinuationsAsynchronously);
        var storefront = Guid.NewGuid();
        var expected = new StorefrontMembershipModel();
        EnsureStorefrontMembershipCommand? membership = null;
        mediator.Send(Arg.Any<EnsureCustomerAccountCommand>(), token).Returns(_ =>
        {
            order.Add("account");
            return account.Task;
        });
        mediator.Send(Arg.Any<EnsureStorefrontMembershipCommand>(), token).Returns(call =>
        {
            order.Add("membership");
            membership = call.ArgAt<EnsureStorefrontMembershipCommand>(0);
            return Task.FromResult(expected);
        });

        var operation = new CustomerStorefrontMembership(mediator).EnsureAsync(Identity, () =>
        {
            order.Add("scope");
            return storefront;
        }, token);
        order.Should().Equal("account");
        operation.IsCompleted.Should().BeFalse();
        var releasedAt = DateTime.UtcNow;
        account.SetResult(new CustomerAccountModel());
        var result = await operation;

        result.Should().BeSameAs(expected);
        order.Should().Equal("account", "scope", "membership");
        membership.Should().NotBeNull();
        membership!.Identity.Should().Be(new CustomerAccountIdentity(Identity.Issuer, Identity.Subject));
        membership.StorefrontId.Should().Be(storefront);
        membership.AuthenticatedAt.Should().BeOnOrAfter(releasedAt).And.BeOnOrBefore(DateTime.UtcNow);
        await mediator.Received(1).Send(Arg.Is<EnsureCustomerAccountCommand>(command => ReferenceEquals(command.Identity, Identity)), token);
        await mediator.Received(1).Send(Arg.Any<EnsureStorefrontMembershipCommand>(), token);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AccountFailureOrCancellationPreventsScopeResolutionAndMembershipAsync(bool canceled)
    {
        var mediator = Substitute.For<IMediator>();
        using var lifetime = new CancellationTokenSource();
        if (canceled)
        {
            lifetime.Cancel();
        }

        var token = lifetime.Token;
        var failure = new InvalidOperationException("fixture-account-failure");
        mediator.Send(Arg.Any<EnsureCustomerAccountCommand>(), token).Returns(canceled
            ? Task.FromCanceled<CustomerAccountModel>(token)
            : Task.FromException<CustomerAccountModel>(failure));
        var resolved = false;
        Func<Task> operation = () => new CustomerStorefrontMembership(mediator).EnsureAsync(Identity, () =>
        {
            resolved = true;
            return Guid.NewGuid();
        }, token);

        if (canceled)
        {
            await operation.Should().ThrowAsync<OperationCanceledException>();
        }
        else
        {
            var actual = await operation.Should().ThrowAsync<InvalidOperationException>();
            actual.Which.Should().BeSameAs(failure);
        }

        resolved.Should().BeFalse();
        await mediator.DidNotReceive().Send(Arg.Any<EnsureStorefrontMembershipCommand>(), token);
    }

    [Fact]
    public async Task ASubsequentScopeRefusalPreservesTheCompletedAccountEnsureWithoutMembershipAsync()
    {
        var mediator = Substitute.For<IMediator>();
        mediator.Send(Arg.Any<EnsureCustomerAccountCommand>(), CancellationToken.None).Returns(new CustomerAccountModel());
        var failure = new InvalidOperationException("fixture-scope-refusal");
        Func<Task> operation = () => new CustomerStorefrontMembership(mediator)
            .EnsureAsync(Identity, () => throw failure, CancellationToken.None);

        var actual = await operation.Should().ThrowAsync<InvalidOperationException>();

        actual.Which.Should().BeSameAs(failure);
        await mediator.Received(1).Send(Arg.Any<EnsureCustomerAccountCommand>(), CancellationToken.None);
        await mediator.DidNotReceive().Send(Arg.Any<EnsureStorefrontMembershipCommand>(), CancellationToken.None);
    }
}
