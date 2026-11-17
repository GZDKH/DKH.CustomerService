using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

/// <summary>Produces review candidates from actual compiler symbols; never rewrites the approved manifest.</summary>
internal static class CustomerDispatchInventory
{
    internal sealed record Candidate(string DispatchType, string DispatchMethod, string DispatchMemberId,
        string[] RequestTypes, string[] DispatchPath, string[] ControlInputs);

    internal static Candidate[] Discover(CSharpCompilation compilation, IMethodSymbol rpc)
    {
        var calls = Calls(compilation, rpc, [], [], new CustomerDispatchContext(), new HashSet<ISymbol>(SymbolEqualityComparer.Default)).ToArray();
        return [.. calls.Where(item => IsApplicationDispatch(item.Call))
            .GroupBy(item => string.Join("/", item.Path) + "|" + item.Call.TargetMethod.OriginalDefinition.GetDocumentationCommentId(), StringComparer.Ordinal)
            .Select(group =>
            {
                var selected = group.First();
                var method = selected.Call.TargetMethod.OriginalDefinition;
                var requests = group.Where(item => method.ContainingAssembly.Identity.Name == "MediatR")
                    .Select(item => item.Context.ResolveInputType(item.Call.Arguments.Single(argument => argument.Parameter?.Ordinal == 0).Value))
                    .Select(type => type.OriginalDefinition.ToDisplayString()).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
                return new Candidate(method.ContainingType.OriginalDefinition.ToDisplayString(), method.Name,
                    method.GetDocumentationCommentId() ?? throw new InvalidOperationException("Application member identity is unresolved."),
                    requests, selected.Path, [.. group.SelectMany(item => item.Controls).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]);
            }).OrderBy(item => string.Join("/", item.DispatchPath), StringComparer.Ordinal)
            .ThenBy(item => item.DispatchMemberId, StringComparer.Ordinal)];
    }

    private static bool IsApplicationDispatch(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (method.ContainingAssembly.Identity.Name == "MediatR" && method.Name == "Send")
        {
            return true;
        }

        var asynchronous = method.ReturnType is INamedTypeSymbol result
            && result.OriginalDefinition.ToDisplayString() is "System.Threading.Tasks.Task" or "System.Threading.Tasks.Task<TResult>"
                or "System.Threading.Tasks.ValueTask" or "System.Threading.Tasks.ValueTask<TResult>";
        if (!asynchronous || method.ContainingAssembly.Identity.Name is not ("DKH.CustomerService.Application" or "MediatR"))
        {
            return false;
        }

        if (method.ContainingAssembly.Identity.Name == "MediatR"
            || !CustomerBoundaryContract.Applications.Contains(method.ContainingType.OriginalDefinition.ToDisplayString(), StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Unreviewed asynchronous Application dispatch: " + method);
        }

        return true;
    }

    private sealed record Located(IInvocationOperation Call, string[] Path, string[] Controls, CustomerDispatchContext Context);

    private static IEnumerable<Located> Calls(CSharpCompilation compilation, IMethodSymbol member,
        string[] path, string[] inheritedControls, CustomerDispatchContext context, HashSet<ISymbol> visited)
    {
        if (!visited.Add(member.OriginalDefinition))
        {
            yield break;
        }

        foreach (var syntax in member.DeclaringSyntaxReferences)
        {
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var expression in syntax.GetSyntax().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (model.GetOperation(expression) is not IInvocationOperation call)
                {
                    continue;
                }

                var controls = inheritedControls.Concat(call.Arguments.Select(argument => CustomerDispatchBinding.ControlInput(call, argument))
                    .Where(identity => identity.Length != 0)).Distinct(StringComparer.Ordinal).ToArray();
                yield return new Located(call, path, controls, context);
                if (SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingAssembly, compilation.Assembly)
                    && call.TargetMethod.MethodKind != MethodKind.LocalFunction
                    && call.TargetMethod.DeclaringSyntaxReferences.Length == 1)
                {
                    var helper = call.TargetMethod.OriginalDefinition.GetDocumentationCommentId()
                        ?? throw new InvalidOperationException("Owned helper identity is unresolved.");
                    foreach (var nested in Calls(compilation, call.TargetMethod, [.. path, helper], controls, context.Follow(call),
                                 new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)))
                    {
                        yield return nested;
                    }
                }
            }
        }
    }
}
