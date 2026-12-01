using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

internal static partial class CustomerDispatchBinding
{
    private static bool CompletesBeforeNormalExit(IInvocationOperation dispatch, IOperation root)
    {
        if (root.SemanticModel is not { } model || ControlFlowGraph.Create(root.Syntax, model) is not { } graph)
        {
            return false;
        }

        var scope = EnclosingCallable(dispatch, root);
        if (ReferenceEquals(scope, root))
        {
            return NoNormalExitWithout(graph, dispatch);
        }

        if (!TryRootWrapper(scope, root, out var wrapper) || !NoNormalExitWithout(graph, wrapper!))
        {
            return false;
        }

        var lowered = graph.Blocks.SelectMany(block => block.Operations.Append(block.BranchValue).OfType<IOperation>())
            .SelectMany(ValueWalk).OfType<IFlowAnonymousFunctionOperation>()
            .SingleOrDefault(function => function.Syntax.SyntaxTree == scope.Syntax.SyntaxTree
                && function.Syntax.Span == scope.Syntax.Span);
        return lowered is not null && NoNormalExitWithout(graph.GetAnonymousFunctionControlFlowGraph(lowered), dispatch);
    }

    private static bool NoNormalExitWithout(ControlFlowGraph graph, IInvocationOperation dispatch)
    {
        bool Matches(IOperation operation) => operation is IInvocationOperation call
            && call.Syntax.SyntaxTree == dispatch.Syntax.SyntaxTree
            && call.Syntax.Span == dispatch.Syntax.Span
            && SymbolEqualityComparer.Default.Equals(call.TargetMethod, dispatch.TargetMethod);
        bool Executes(BasicBlock block) => block.Operations.Append(block.BranchValue).OfType<IOperation>()
            .SelectMany(ValueWalk).Any(Matches);

        var visited = new HashSet<int>();
        var pending = new Queue<BasicBlock>();
        pending.Enqueue(graph.Blocks[0]);
        foreach (var handler in CatchEntries(graph.Root))
        {
            pending.Enqueue(graph.Blocks[handler]);
        }

        var foundDispatch = false;
        while (pending.TryDequeue(out var block))
        {
            if (!block.IsReachable || !visited.Add(block.Ordinal))
            {
                continue;
            }

            if (Executes(block))
            {
                foundDispatch = true;
                continue;
            }

            if (block.Kind == BasicBlockKind.Exit)
            {
                return false;
            }

            foreach (var edge in new[] { block.FallThroughSuccessor, block.ConditionalSuccessor })
            {
                if (edge is { Destination: { } next, Semantics: ControlFlowBranchSemantics.Regular or ControlFlowBranchSemantics.Return })
                {
                    pending.Enqueue(next);
                }
            }
        }

        return foundDispatch;
    }

    private static IEnumerable<int> CatchEntries(ControlFlowRegion region)
    {
        if (region.Kind == ControlFlowRegionKind.Catch)
        {
            yield return region.FirstBlockOrdinal;
        }

        foreach (var index in region.NestedRegions.SelectMany(CatchEntries))
        {
            yield return index;
        }
    }
}
