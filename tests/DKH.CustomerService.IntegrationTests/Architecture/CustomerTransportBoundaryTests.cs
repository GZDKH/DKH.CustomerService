using System.Security.Cryptography;
using System.Text.Json;
using DKH.CommerceNetworkService.IntegrationTests.Architecture;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

public sealed partial class CustomerTransportBoundaryTests
{
    private const string EngineManifestSha256 = "d06b84dae35eaf7aac0076f4543ad25cc2ea7f9cf2238cb7ce9e0d7941588658";
    private static readonly JsonSerializerOptions EvidenceJsonOptions = new() { WriteIndented = true };

    [Fact]
    public void Every_current_registered_production_rpc_has_an_explicit_compiler_bound_disposition()
    {
        var target = CustomerBoundaryCompilation.FindTarget();
        VerifyEngineBinding(target.RepositoryRoot);
        var fixture = CustomerBoundaryCompilation.Current;
        var compilation = fixture.Compilation;
        var manifest = ReadManifest();
        var transports = Types(compilation.Assembly.GlobalNamespace).Where(IsGrpcTransport).ToArray();
        var actual = transports.SelectMany(type => type.GetMembers().OfType<IMethodSymbol>()
            .Where(method => method.IsOverride && method.DeclaringSyntaxReferences.Length != 0)
            .Select(method => (Transport: type.ToDisplayString(), Method: method))).ToArray();
        var calls = compilation.SyntaxTrees.SelectMany(tree =>
        {
            var model = compilation.GetSemanticModel(tree);
            return tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Select(syntax => model.GetOperation(syntax)).OfType<IInvocationOperation>();
        }).ToArray();
        var registered = calls.Where(call => call.TargetMethod.Name == "MapService"
                && call.TargetMethod.TypeArguments.Length == 1
                && call.TargetMethod.ContainingAssembly.Identity.Name.StartsWith("DKH.Platform.", StringComparison.Ordinal))
            .Select(call => call.TargetMethod.TypeArguments.Single().ToDisplayString())
            .Where(name => transports.Any(type => type.ToDisplayString() == name)).ToArray();
        registered.Should().OnlyHaveUniqueItems();
        registered.Should().BeEquivalentTo(transports.Select(type => type.ToDisplayString()),
            "both Api/Grpc/Services and Api/Services source surfaces must be registered and inventoried");

        var httpNames = new[] { "MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch", "MapMethods", "MapControllers" };
        calls.Where(call => httpNames.Contains(call.TargetMethod.Name, StringComparer.Ordinal)
            && call.TargetMethod.ContainingAssembly.Identity.Name.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal))
            .Should().BeEmpty("an added owned HTTP surface requires an explicit disposition");
        Types(compilation.Assembly.GlobalNamespace).Where(type => Bases(type).Any(parent =>
            parent.ToDisplayString() == "Microsoft.AspNetCore.Mvc.ControllerBase"))
            .Should().BeEmpty("an added owned controller requires an explicit disposition");

        var output = Path.Combine(target.RepositoryRoot, "tests", "DKH.CustomerService.IntegrationTests", "obj", "a71-customer57");
        Directory.CreateDirectory(output);
        fixture.SaveInstanceCompilerEvidence(Path.Combine(output, "compiler-evidence.json"));
        File.WriteAllText(Path.Combine(output, "dispatch-candidates.json"), JsonSerializer.Serialize(actual.Select(item => new
        {
            item.Transport,
            Method = item.Method.Name,
            DeclarationId = item.Method.GetDocumentationCommentId(),
            ReplyType = item.Method.ReturnType.ToDisplayString(),
            CandidateBindings = CustomerDispatchInventory.Discover(compilation, item.Method),
            Calls = SourceCalls(compilation, item.Method, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
                .Select(call => new
                {
                    Member = call.TargetMethod.OriginalDefinition.GetDocumentationCommentId(),
                    Assembly = call.TargetMethod.ContainingAssembly.Identity.Name,
                    ResultType = call.TargetMethod.ReturnType.ToDisplayString(),
                    ArgumentTypes = call.Arguments.Select(argument => argument.Value.Type?.ToDisplayString()).ToArray(),
                }).ToArray(),
            Scope = "Authoring discovery only; not an approved manifest or passing enforcement receipt",
        }), EvidenceJsonOptions));

        actual.Select(item => item.Transport + ":" + item.Method.Name).Should().BeEquivalentTo(
            manifest.Operations.Select(operation => operation.Transport + ":" + operation.Method),
            "new, removed or renamed RPCs require a reviewed individual disposition");
        manifest.Operations.Select(operation => operation.Transport + ":" + operation.Method).Should().OnlyHaveUniqueItems();

        var results = manifest.Operations.Select(operation =>
        {
            var member = actual.Single(item => item.Transport == operation.Transport && item.Method.Name == operation.Method).Method;
            var declarationId = member.GetDocumentationCommentId() ?? throw new InvalidOperationException("RPC identity missing.");
            var roles = CustomerBoundaryContract.Roles(operation.Transport, operation.Method, declarationId);
            CustomerDispatchEvidence[] dispatch = [];
            string? dispatchFailure = null;
            try
            {
                dispatch = CustomerDispatchBinding.VerifyAll(compilation, member, operation);
            }
            catch (InvalidOperationException error)
            {
                dispatchFailure = error.Message;
            }

            ProductionAnalysis? analysis = null;
            string? analysisFailure = null;
            try
            {
                analysis = ProductionBoundaryKernel.Analyze(compilation, roles);
            }
            catch (InvalidOperationException error)
            {
                analysisFailure = error.Message;
            }

            return new
            {
                Operation = operation,
                DeclarationId = declarationId,
                Roles = roles,
                Analysis = analysis,
                AnalysisFailure = analysisFailure,
                Dispatch = dispatch,
                DispatchFailure = dispatchFailure,
            };
        }).ToArray();
        File.WriteAllText(Path.Combine(output, "production-roles.json"), JsonSerializer.Serialize(new
        {
            Target = target,
            EngineBindingState = "accepted-immutable-publisher-binding",
            EngineManifestSha256,
            Operations = results,
            Scope = "Customer owner only; no production business acceptance or global A7.1 acceptance",
        }, EvidenceJsonOptions));
        results.Where(result => result.DispatchFailure is not null)
            .Select(result => result.DeclarationId + ": " + result.DispatchFailure).Should().BeEmpty(
                "all actual RPC binding failures are captured together before qualification can pass");
        results.Where(result => result.AnalysisFailure is not null)
            .Select(result => result.DeclarationId + ": " + result.AnalysisFailure).Should().BeEmpty(
                "unresolved canonical analysis cannot qualify any owner operation");
        foreach (var result in results)
        {
            result.Operation.Disposition.Should().NotBeNullOrWhiteSpace();
            result.Analysis!.Findings.Should().BeEmpty(result.DeclarationId);
            if (result.Operation.ApplicationDelegationRequired)
            {
                result.Analysis!.ApplicationDelegations.Should().BeGreaterThan(0, result.DeclarationId);
            }
        }

        fixture.VerifyCapturedInputs();
    }

    [Fact]
    public void Qualification_requires_the_accepted_immutable_engine_binding()
        => VerifyEngineBinding(CustomerBoundaryCompilation.FindTarget().RepositoryRoot);

    private static void VerifyEngineBinding(string repositoryRoot)
    {
        var directory = Path.Combine(repositoryRoot, "tests", "DKH.CustomerService.IntegrationTests", "Architecture", "Engine");
        File.Exists(Path.Combine(directory, "engine-candidate.json")).Should().BeFalse(
            "authoring-only producer source cannot qualify receiving delivery");
        var bytes = File.ReadAllBytes(Path.Combine(directory, "engine-binding.json"));
        Convert.ToHexStringLower(SHA256.HashData(bytes)).Should().Be(EngineManifestSha256,
            "qualification requires the exact accepted AgentRules publisher manifest");
        using var manifest = JsonDocument.Parse(bytes);
        foreach (var member in manifest.RootElement.GetProperty("engine_members").EnumerateArray())
        {
            var actual = File.ReadAllBytes(Path.Combine(directory, member.GetProperty("bundle_name").GetString()!));
            actual.LongLength.Should().Be(member.GetProperty("bytes").GetInt64());
            Convert.ToHexStringLower(SHA256.HashData(actual)).Should().Be(member.GetProperty("sha256").GetString());
        }
    }

    private static CSharpCompilation ReplaceBody(CSharpCompilation compilation, IMethodSymbol member, string body)
    {
        var syntax = (MethodDeclarationSyntax)member.DeclaringSyntaxReferences.Single().GetSyntax();
        var changed = syntax.WithExpressionBody(null).WithSemicolonToken(default)
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                SyntaxFactory.Token(SyntaxKind.OverrideKeyword), SyntaxFactory.Token(SyntaxKind.AsyncKeyword)))
            .WithBody((BlockSyntax)SyntaxFactory.ParseStatement("{ " + body + " }"));
        var tree = syntax.SyntaxTree;
        var result = compilation.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(tree.GetRoot().ReplaceNode(syntax, changed), tree.Options));
        SemanticCompilationFixture.RequireCompilation(result);
        return result;
    }

    private static CustomerBoundaryManifest ReadManifest()
    {
        using var stream = typeof(CustomerTransportBoundaryTests).Assembly.GetManifestResourceStream(
            "DKH.CustomerService.IntegrationTests.Architecture.customer-boundaries.json")
            ?? throw new InvalidOperationException("Customer boundary manifest is missing.");
        return JsonSerializer.Deserialize<CustomerBoundaryManifest>(stream)
            ?? throw new InvalidOperationException("Customer boundary manifest is empty.");
    }

    private static bool IsGrpcTransport(INamedTypeSymbol type)
        => type.DeclaringSyntaxReferences.Length != 0 && Bases(type).Any(parent => parent.GetAttributes()
            .Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Grpc.Core.BindServiceMethodAttribute"));

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol type)
    {
        for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
        {
            yield return parent;
        }
    }

    private static IEnumerable<INamedTypeSymbol> Types(INamespaceSymbol scope)
    {
        foreach (var type in scope.GetTypeMembers())
        {
            yield return type;
            foreach (var nested in Nested(type))
            {
                yield return nested;
            }
        }

        foreach (var child in scope.GetNamespaceMembers())
        {
            foreach (var type in Types(child))
            {
                yield return type;
            }
        }
    }

    private static IEnumerable<INamedTypeSymbol> Nested(INamedTypeSymbol type)
    {
        foreach (var child in type.GetTypeMembers())
        {
            yield return child;
            foreach (var nested in Nested(child))
            {
                yield return nested;
            }
        }
    }

    private static IEnumerable<IInvocationOperation> SourceCalls(CSharpCompilation compilation, IMethodSymbol member, HashSet<ISymbol> visited)
    {
        if (!visited.Add(member.OriginalDefinition))
        {
            yield break;
        }

        foreach (var syntax in member.DeclaringSyntaxReferences)
        {
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var invocation in syntax.GetSyntax().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (model.GetOperation(invocation) is not IInvocationOperation call)
                {
                    continue;
                }

                yield return call;
                if (SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingAssembly, compilation.Assembly)
                    && call.TargetMethod.MethodKind != MethodKind.LocalFunction)
                {
                    foreach (var nested in SourceCalls(compilation, call.TargetMethod, visited))
                    {
                        yield return nested;
                    }
                }
            }
        }
    }
}
