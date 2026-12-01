using DKH.CommerceNetworkService.IntegrationTests.Architecture;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DKH.CustomerService.IntegrationTests.Architecture;

public sealed partial class CustomerTransportBoundaryTests
{
    private const string VerificationTransport = "DKH.CustomerService.Api.Services.ContactVerificationGrpcService";
    private const string VerificationDispatch = "verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.UserId, request.Email, request.Code, context.CancellationToken)";

    [Fact]
    public void The_actual_verification_dispatch_and_equivalent_awaited_result_remain_admitted()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = VerificationMember(original);
        var contract = VerificationContract();
        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().ContainSingle();
        var mutated = ReplaceBody(original, member, "var reply = await " + VerificationDispatch + "; return reply;");
        var changed = VerificationMember(mutated);
        CustomerDispatchBinding.VerifyAll(mutated, changed, contract).Should().ContainSingle();
        ProductionBoundaryKernel.Analyze(mutated, CustomerBoundaryContract.Roles(
            VerificationTransport, "VerifyEmail", changed.GetDocumentationCommentId()!)).Findings.Should().BeEmpty();
    }

    [Fact]
    public void A_registered_Rpc_cannot_fall_back_to_its_generated_base_implementation()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var source = VerificationMember(original).DeclaringSyntaxReferences.Single();
        var tree = source.SyntaxTree;
        var root = tree.GetRoot().RemoveNode(source.GetSyntax(), SyntaxRemoveOptions.KeepNoTrivia)!;
        var mutated = original.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(root, tree.Options));
        SemanticCompilationFixture.RequireCompilation(mutated);
        var transport = mutated.GetTypeByMetadataName(VerificationTransport)!;

        Action inventory = () => _ = RegisteredRpcImplementations(transport).ToArray();
        inventory.Should().Throw<InvalidOperationException>().WithMessage("*no owned implementation*VerifyEmail*");
    }

    [Theory]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.UserId, request.Email, request.Code, CancellationToken.None);", "*cancellation token*")]
    [InlineData("return await verification.VerifyEmailAsync(Guid.Empty, request.UserId, request.Email, request.Code, context.CancellationToken);", "*caller request input*")]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), \"fixture-substitute-user\", request.Email, request.Code, context.CancellationToken);", "*caller request input*")]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.UserId, \"fixture-substitute-contact\", request.Code, context.CancellationToken);", "*caller request input*")]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.UserId, request.Email, \"fixture-substitute-code\", context.CancellationToken);", "*caller request input*")]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.UserId, request.Email, request.Email, context.CancellationToken);", "*exact caller request input (code)*")]
    [InlineData("return await verification.VerifyEmailAsync(ResolveStorefrontId(request.StorefrontId), request.Email, request.UserId, request.Code, context.CancellationToken);", "*exact caller request input (userId)*")]
    [InlineData("request = new VerifyEmailRequest(); return await " + VerificationDispatch + ";", "*binding parameter*")]
    [InlineData("await " + VerificationDispatch + "; return new VerifyEmailResponse();", "*completion/result is discarded*")]
    [InlineData("return (await " + VerificationDispatch + ").Result is not null ? new VerifyEmailResponse() : new VerifyEmailResponse();", "*completion/result is discarded*")]
    [InlineData("VerifyEmailResponse Adapt(VerifyEmailResponse unused) { _ = unused; return new VerifyEmailResponse(); } return Adapt(await " + VerificationDispatch + ");", "*completion/result is discarded*")]
    [InlineData("var reply = await " + VerificationDispatch + "; reply.Result = new DKH.CustomerService.Contracts.Customer.Models.ContactVerification.v1.VerificationResultModel(); return reply;", "*completion/result is discarded*")]
    [InlineData("Func<Task<VerifyEmailResponse>> unused = () => " + VerificationDispatch + "; _ = unused; await Task.Yield(); return new VerifyEmailResponse();", "*completion/result is discarded*")]
    [InlineData("_ = verification.ToString(); await Task.Yield(); return new VerifyEmailResponse();", "*Required typed dispatch*")]
    public void Verification_dispatch_refuses_substituted_inputs_lifetime_or_discarded_completion(string body, string failure)
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var member = VerificationMember(original);
        var contract = VerificationContract();
        CustomerDispatchBinding.VerifyAll(original, member, contract).Should().ContainSingle();
        var mutated = ReplaceBody(original, member, body);
        Action verify = () => CustomerDispatchBinding.Verify(mutated, VerificationMember(mutated), contract);
        verify.Should().Throw<InvalidOperationException>().WithMessage(failure);
    }

    [Theory]
    [InlineData("Repository", "var repository = (DKH.CustomerService.Application.Abstractions.ICustomerRepository)null!; _ = await repository.GetByUserIdAsync(Guid.Empty, \"fixture-user\", context.CancellationToken);")]
    [InlineData("Repository", "var db = (DKH.CustomerService.Application.Abstractions.IAppDbContext)null!; _ = await db.SaveChangesAsync(context.CancellationToken);")]
    [InlineData("BusinessDecision", "_ = DKH.CustomerService.Domain.Entities.CustomerProfile.CustomerProfileEntity.Create(Guid.Empty, \"fixture-user\", \"Fixture\");")]
    public void An_actual_compiled_forbidden_operation_cannot_hide_beside_a_valid_dispatch(string kind, string forbidden)
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var mutated = ReplaceBody(original, VerificationMember(original), forbidden + " return await " + VerificationDispatch + ";");
        var member = VerificationMember(mutated);
        CustomerDispatchBinding.Verify(mutated, member, VerificationContract()).Should().ContainSingle();
        var analysis = ProductionBoundaryKernel.Analyze(mutated, CustomerBoundaryContract.Roles(
            VerificationTransport, "VerifyEmail", member.GetDocumentationCommentId()!));
        analysis.ApplicationDelegations.Should().BeGreaterThan(0);
        analysis.Findings.Should().Contain(finding => finding.Kind == kind
            && finding.OwnerAssembly == "DKH.CustomerService.Api");
    }

    [Fact]
    public void An_owned_cross_type_helper_cannot_hide_persistence_beside_a_valid_dispatch()
    {
        var original = CustomerBoundaryCompilation.Current.Compilation;
        var fixture = CSharpSyntaxTree.ParseText("""
            internal static class CustomerBoundaryControlHelper
            {
                internal static async System.Threading.Tasks.Task Persist(System.Threading.CancellationToken token)
                {
                    var db = (DKH.CustomerService.Application.Abstractions.IAppDbContext)null!;
                    await db.SaveChangesAsync(token);
                }
            }
            """, (CSharpParseOptions)VerificationMember(original).DeclaringSyntaxReferences.Single().SyntaxTree.Options,
            path: "CustomerBoundaryControlHelper.cs");
        var withHelper = original.AddSyntaxTrees(fixture);
        var mutated = ReplaceBody(withHelper, VerificationMember(withHelper),
            "await CustomerBoundaryControlHelper.Persist(context.CancellationToken); return await " + VerificationDispatch + ";");
        var member = VerificationMember(mutated);
        var roles = CustomerBoundaryContract.Roles(VerificationTransport, "VerifyEmail", member.GetDocumentationCommentId()!);

        AnalyzeOwnerOperation(mutated, member, roles).Findings
            .Should().Contain(finding => finding.Kind == "Repository" && finding.Path == "CustomerBoundaryControlHelper.cs");
    }

    private static IMethodSymbol VerificationMember(CSharpCompilation compilation)
        => compilation.GetTypeByMetadataName(VerificationTransport)!.GetMembers("VerifyEmail").OfType<IMethodSymbol>().Single();

    private static CustomerBoundaryOperation VerificationContract()
        => ReadManifest().Operations.Single(operation => operation.Transport == VerificationTransport && operation.Method == "VerifyEmail");
}
