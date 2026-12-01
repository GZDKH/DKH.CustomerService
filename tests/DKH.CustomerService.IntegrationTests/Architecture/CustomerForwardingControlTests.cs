using System.Text;
using DKH.CommerceNetworkService.IntegrationTests.Architecture;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

public sealed partial class CustomerTransportBoundaryTests
{
    private const string AddressTransport = "DKH.CustomerService.Api.Services.CustomerAddressGrpcService";
    private const string RecipientTransport = "DKH.CustomerService.Api.Grpc.Services.NotificationRecipient.v2.NotificationRecipientGrpcService";

    [Fact]
    public void Generic_owner_helper_retains_the_actual_concrete_request_and_reply()
    {
        var compilation = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(compilation, AddressTransport, "GetAddress");
        var contract = OwnerContract(AddressTransport, "GetAddress");
        contract.RequestTypes.Should().Equal("DKH.CustomerService.Application.Addresses.GetAddress.GetAddressQuery");
        var result = CustomerDispatchBinding.VerifyAll(compilation, member, contract);
        result.Should().ContainSingle();
        result.Single().ResultType.Should().Be("System.Threading.Tasks.Task<DKH.CustomerService.Contracts.Customer.Api.CustomerAddressManagement.v1.GetAddressResponse>");
    }

    [Fact]
    public void A_compiling_same_reply_forgery_cannot_replace_the_concrete_request_through_a_generic_helper()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var declaration = CSharpSyntaxTree.ParseText("""
            namespace DKH.CustomerService.Api.Services;
            internal sealed record ForgedAddressQuery(System.Guid Storefront, string User, System.Guid Address)
                : MediatR.IRequest<DKH.CustomerService.Contracts.Customer.Api.CustomerAddressManagement.v1.GetAddressResponse>;
            """, (CSharpParseOptions)original.SyntaxTrees.First().Options, "a71-customer-request-forgery.cs", Encoding.UTF8);
        var extended = original.AddSyntaxTrees(declaration);
        var mutated = ReplaceBody(extended, OwnerMember(extended, AddressTransport, "GetAddress"),
            "return await SendForOwnerAsync(new ForgedAddressQuery(ResolveStorefrontId(request.StorefrontId), request.UserId, request.AddressId!.ToGuid()), context);");
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, AddressTransport, "GetAddress"), OwnerContract(AddressTransport, "GetAddress"));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*inventory changed*");
    }

    [Fact]
    public void Generic_helper_context_cannot_be_replaced_even_with_the_correct_request_and_reply()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var mutated = ReplaceBody(original, OwnerMember(original, AddressTransport, "GetAddress"),
            "return await SendForOwnerAsync(new GetAddressQuery(ResolveStorefrontId(request.StorefrontId), request.UserId, request.AddressId!.ToGuid()), null!);");
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, AddressTransport, "GetAddress"), OwnerContract(AddressTransport, "GetAddress"));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*operation control inputs changed*");
    }

    [Fact]
    public void Generic_helper_cannot_replace_the_actual_caller_token_with_None()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var helper = OwnerMember(original, AddressTransport, "SendForOwnerAsync");
        var syntax = (MethodDeclarationSyntax)helper.DeclaringSyntaxReferences.Single().GetSyntax();
        var changed = syntax.WithExpressionBody(null).WithSemicolonToken(default)
            .WithBody((BlockSyntax)SyntaxFactory.ParseStatement("{ return await mediator.Send(request, CancellationToken.None); }"));
        var mutated = ReplaceOwnerMethod(original, syntax, changed);
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, AddressTransport, "GetAddress"), OwnerContract(AddressTransport, "GetAddress"));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*cancellation token*");
    }

    [Theory]
    [InlineData("CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None, http.RequestAborted)", "")]
    [InlineData("CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, CancellationToken.None)", "")]
    [InlineData("new CancellationTokenSource()", "")]
    [InlineData("CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, http.RequestAborted)", "window.TryReset();")]
    [InlineData("CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, http.RequestAborted)", "var escaped = window; _ = escaped;")]
    [InlineData("CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, http.RequestAborted)", "http.RequestAborted = CancellationToken.None;")]
    public void Linked_window_requires_both_actual_lifetimes_and_a_non_escaping_non_resettable_source(string factory, string extra)
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, RecipientTransport, "GetBudgetChangeRecipient");
        var contract = OwnerContract(RecipientTransport, "GetBudgetChangeRecipient");
        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().ContainSingle();
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var model = original.GetSemanticModel(syntax.SyntaxTree);
        var link = syntax.DescendantNodes().OfType<InvocationExpressionSyntax>().Single(node =>
            model.GetOperation(node) is IInvocationOperation call && call.TargetMethod.Name == "CreateLinkedTokenSource"
            && call.TargetMethod.ContainingType.ToDisplayString() == "System.Threading.CancellationTokenSource");
        var changed = syntax.ReplaceNode(link, SyntaxFactory.ParseExpression(factory));
        if (extra.Length != 0)
        {
            var statements = changed.Body!.Statements;
            var index = statements.Select((statement, position) => (statement, position)).Single(item =>
                item.statement is LocalDeclarationStatementSyntax local && local.Declaration.Variables.Any(variable => variable.Identifier.ValueText == "window")).position;
            var inserted = ((BlockSyntax)SyntaxFactory.ParseStatement("{ " + extra + " }")).Statements;
            changed = changed.WithBody(changed.Body.WithStatements(statements.InsertRange(index + 1, inserted)));
        }

        var mutated = ReplaceOwnerMethod(original, syntax, changed);
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, RecipientTransport, "GetBudgetChangeRecipient"), contract);
        verify.Should().Throw<InvalidOperationException>().WithMessage("*cancellation token*");
    }

    [Fact]
    public void A_void_command_cannot_discard_its_error_mapping_wrapper_completion()
    {
        const string transport = "DKH.CustomerService.Api.Services.CustomerAccountAdminGrpcService";
        const string method = "DeleteCustomerAccount";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var contract = OwnerContract(transport, method);
        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().ContainSingle();
        var mutated = ReplaceBody(original, member,
            "_ = ExecuteAsync(() => mediator.Send(new DeleteAdminCustomerAccountCommand(request.AccountId!.ToGuid()), context.CancellationToken)); await Task.Yield(); return new Empty();");
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated, OwnerMember(mutated, transport, method), contract);
        verify.Should().Throw<InvalidOperationException>().WithMessage("*completion/result is discarded*");
    }

    [Fact]
    public void A_literal_expiry_cannot_replace_the_actual_authenticated_notification_caller()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, RecipientTransport, "GetBudgetChangeRecipient");
        var contract = OwnerContract(RecipientTransport, "GetBudgetChangeRecipient");
        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().ContainSingle();
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var model = original.GetSemanticModel(syntax.SyntaxTree);
        var expiry = syntax.DescendantNodes().OfType<MemberAccessExpressionSyntax>().Single(node =>
            model.GetOperation(node) is IPropertyReferenceOperation property && property.Property.Name == "TokenValidUntil");
        var mutated = ReplaceOwnerMethod(original, syntax, syntax.ReplaceNode(expiry,
            SyntaxFactory.ParseExpression("DateTimeOffset.MaxValue")));
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, RecipientTransport, "GetBudgetChangeRecipient"), contract);
        verify.Should().Throw<InvalidOperationException>().WithMessage("*caller request input (callerValidUntil)*");
    }

    [Fact]
    public void A_completed_task_cannot_replace_the_authenticated_notification_callback()
    {
        const string method = "GetBudgetChangeRecipient";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, RecipientTransport, method);
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var callback = syntax.DescendantNodes().OfType<ArgumentSyntax>().Single(argument => argument.Expression.ToString() == "Current");
        var changed = syntax.ReplaceNode(callback.Expression, SyntaxFactory.ParseExpression("_ => Task.CompletedTask"));
        var mutated = ReplaceOwnerMethod(original, syntax, changed);

        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, RecipientTransport, method), OwnerContract(RecipientTransport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*reviewed caller callback*");
    }

    [Fact]
    public void A_technical_stream_cannot_substitute_its_caller_token()
    {
        const string transport = "DKH.CustomerService.Api.Grpc.Services.DataExchangeService";
        const string method = "ImportStream";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var model = original.GetSemanticModel(syntax.SyntaxTree);
        var move = syntax.DescendantNodes().OfType<InvocationExpressionSyntax>().Single(node =>
            model.GetOperation(node) is IInvocationOperation call && call.TargetMethod.Name == "MoveNext");
        var token = move.ArgumentList.Arguments.Single().Expression;
        var mutated = ReplaceOwnerMethod(original, syntax,
            syntax.ReplaceNode(token, SyntaxFactory.ParseExpression("CancellationToken.None")));
        var contract = OwnerContract(transport, method);

        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().HaveCount(3);
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated, OwnerMember(mutated, transport, method), contract);
        verify.Should().Throw<InvalidOperationException>().WithMessage("*exact caller cancellation token*MoveNext*");
    }

    [Fact]
    public void A_technical_helper_cannot_overwrite_its_forwarded_token()
    {
        const string transport = "DKH.CustomerService.Api.Grpc.Services.DataExchangeService";
        const string method = "Import";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var helper = OwnerMember(original, transport, "ImportAsync");
        var syntax = (MethodDeclarationSyntax)helper.DeclaringSyntaxReferences.Single().GetSyntax();
        var altered = syntax.WithExpressionBody(null).WithSemicolonToken(default).WithBody(SyntaxFactory.Block(
            SyntaxFactory.ParseStatement("ct = CancellationToken.None;"),
            SyntaxFactory.ReturnStatement(syntax.ExpressionBody!.Expression)));
        var mutated = ReplaceOwnerMethod(original, syntax, altered);

        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*exact caller cancellation token*ImportAsync*");
    }

    [Fact]
    public void A_technical_revoke_cannot_replace_the_reviewed_grant_id()
    {
        const string transport = "DKH.CustomerService.Api.Grpc.Services.CustomerGrantsGrpcService";
        const string method = "RevokeAccess";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var revoke = syntax.DescendantNodes().OfType<InvocationExpressionSyntax>().Single(call =>
            call.Expression is MemberAccessExpressionSyntax access && access.Name.Identifier.ValueText == "RevokeAsync");
        var id = revoke.ArgumentList.Arguments[0].Expression;
        var mutated = ReplaceOwnerMethod(original, syntax, syntax.ReplaceNode(id, SyntaxFactory.ParseExpression("Guid.Empty")));

        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*input or result binding changed*RevokeAsync*");
    }

    [Theory]
    [InlineData("new CustomerAccountIdentity(\"other-issuer\", \"other-subject\")")]
    [InlineData("ResolveIdentity(context) with { Subject = \"other-subject\" }")]
    public void A_command_cannot_hide_an_actor_substitution_with_other_valid_inputs(string replacement)
    {
        const string transport = "DKH.CustomerService.Api.Services.CustomerAccountGrpcService";
        const string method = "UpdateCustomerAccount";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var identity = syntax.DescendantNodes().OfType<InvocationExpressionSyntax>().Single(call =>
            call.Expression is IdentifierNameSyntax { Identifier.ValueText: "ResolveIdentity" });
        var altered = syntax.ReplaceNode(identity, SyntaxFactory.ParseExpression(replacement));
        var mutated = ReplaceOwnerMethod(original, syntax, altered);

        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*authenticated Customer account identity*");
    }

    [Fact]
    public void A_technical_acknowledgement_cannot_bypass_revocation()
    {
        const string transport = "DKH.CustomerService.Api.Grpc.Services.CustomerGrantsGrpcService";
        const string method = "RevokeAccess";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var mutated = ReplaceBody(original, member, """
            if (request.GrantId is null) return new RevokeAccessResponse();
            await grantsService.RevokeAsync(request.GrantId.ToGuid(), context.CancellationToken);
            return new RevokeAccessResponse();
            """);
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*input or result binding changed*RevokeAsync*");
    }

    [Fact]
    public void An_owned_delivery_consent_mapper_cannot_discard_the_dispatch_result()
    {
        const string transport = "DKH.CustomerService.Api.Services.DeliveryContactGrpcService";
        const string method = "RecordDeliveryContactConsent";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var mapper = original.GetTypeByMetadataName(transport)!.GetMembers("Map").OfType<IMethodSymbol>()
            .Single(candidate => candidate.Parameters.Single().Type.Name == "DeliveryContactConsentView");
        var syntax = (MethodDeclarationSyntax)mapper.DeclaringSyntaxReferences.Single().GetSyntax();
        var mutated = ReplaceOwnerMethod(original, syntax, syntax.WithExpressionBody(
            SyntaxFactory.ArrowExpressionClause(SyntaxFactory.ParseExpression("new DeliveryContactConsentModel()"))));
        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*completion/result is discarded*");
    }

    [Fact]
    public void A_normal_acknowledgement_cannot_bypass_the_required_dispatch()
    {
        const string transport = "DKH.CustomerService.Api.Services.CustomerAccountAdminGrpcService";
        const string method = "DeleteCustomerAccount";
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = OwnerMember(original, transport, method);
        var mutated = ReplaceBody(original, member,
            "if (request.AccountId is null) return new Empty(); await ExecuteAsync(() => mediator.Send(new DeleteAdminCustomerAccountCommand(request.AccountId!.ToGuid()), context.CancellationToken)); return new Empty();");

        Action verify = () => CustomerDispatchBinding.VerifyAll(mutated,
            OwnerMember(mutated, transport, method), OwnerContract(transport, method));
        verify.Should().Throw<InvalidOperationException>().WithMessage("*completion/result is discarded*");
    }

    private static IMethodSymbol OwnerMember(CSharpCompilation compilation, string transport, string method)
        => compilation.GetTypeByMetadataName(transport)!.GetMembers(method).OfType<IMethodSymbol>().Single();

    private static CustomerBoundaryOperation OwnerContract(string transport, string method)
        => ReadManifest().Operations.Single(operation => operation.Transport == transport && operation.Method == method);

    private static CSharpCompilation ReplaceOwnerMethod(CSharpCompilation compilation, MethodDeclarationSyntax original, MethodDeclarationSyntax changed)
    {
        var tree = original.SyntaxTree;
        var result = compilation.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(tree.GetRoot().ReplaceNode(original, changed), tree.Options));
        SemanticCompilationFixture.RequireCompilation(result);
        return result;
    }
}
