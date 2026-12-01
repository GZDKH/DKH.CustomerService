using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

internal static partial class CustomerDispatchBinding
{
    private static CustomerDispatchEvidence[] VerifyTechnicalCalls(CSharpCompilation compilation, IMethodSymbol rpc,
        CustomerBoundaryOperation contract)
    {
        var syntax = rpc.DeclaringSyntaxReferences.Single();
        var root = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
        var operations = Walk(root).ToArray();
        var context = rpc.Parameters.Single(parameter => parameter.Type.ToDisplayString() == "Grpc.Core.ServerCallContext");
        var located = CustomerDispatchInventory.Locate(compilation, rpc, root).ToArray();
        if (contract.ReservedReply)
        {
            if (located is not [{ Call: var reply }] || !IsReservedReply(reply, root))
            {
                throw new InvalidOperationException("Reserved RPC reply or effects changed: " + rpc);
            }

            return [];
        }

        var expected = contract.TechnicalCalls ?? throw new InvalidOperationException("Reviewed technical bindings are missing: " + rpc);
        var actual = located.Where(item => IsTechnicalEffect(item.Call.TargetMethod)).ToArray();
        if (actual.Length != expected.Count || actual.Select(item => item.Call.TargetMethod.OriginalDefinition.GetDocumentationCommentId())
            .Distinct(StringComparer.Ordinal).Count() != actual.Length)
        {
            throw new InvalidOperationException("Technical call inventory changed: " + rpc);
        }

        var evidence = new List<CustomerDispatchEvidence>();
        foreach (var item in actual)
        {
            var call = item.Call;
            var member = call.TargetMethod.OriginalDefinition.GetDocumentationCommentId()!;
            if (!expected.TryGetValue(member, out var resultUse))
            {
                throw new InvalidOperationException("Undeclared technical effect: " + member);
            }

            var token = call.Arguments.SingleOrDefault(argument => argument.Parameter?.Type.ToDisplayString() == "System.Threading.CancellationToken");
            if (token is not null && !TechnicalCallerToken(item, context))
            {
                throw new InvalidOperationException("Technical effect lost the exact caller cancellation token: " + member);
            }

            var transportCall = item.ForwardingCalls.FirstOrDefault() ?? call;
            if (!TechnicalResultBound(item, transportCall, resultUse, rpc, operations)
                || !TechnicalInputsBound(call, rpc, operations))
            {
                throw new InvalidOperationException("Technical effect input or result binding changed: " + member);
            }

            evidence.Add(new CustomerDispatchEvidence(member, "", call.TargetMethod.ReturnType.ToDisplayString(),
                token is null ? "" : context.Name + ".CancellationToken"));
        }

        return [.. evidence];
    }

    private static bool IsTechnicalEffect(IMethodSymbol method)
    {
        var owner = method.ContainingType.OriginalDefinition.ToDisplayString();
        return owner.StartsWith("DKH.Platform.Authorization.ResourceAccess.", StringComparison.Ordinal)
            || owner.StartsWith("DKH.Platform.DataExchange.", StringComparison.Ordinal)
            || owner is "DKH.Platform.Http.Client.IPlatformOutboundTransfer" or "Grpc.Core.IAsyncStreamReader<T>"
                or "Grpc.Core.IAsyncStreamWriter<T>"
            || owner == "DKH.Platform.Identity.IPlatformCurrentUser" && method.Name == "IsInRole";
    }

    private static bool TechnicalCallerToken(CustomerDispatchInventory.Located item, IParameterSymbol context)
    {
        foreach (var call in item.ForwardingCalls.Append(item.Call))
        {
            var token = call.Arguments.SingleOrDefault(argument => argument.Parameter?.Type.ToDisplayString() == "System.Threading.CancellationToken");
            IOperation root = call;
            while (root.Parent is { } parent)
            {
                root = parent;
            }

            IOperation[] operations = [.. Walk(root)];
            if (token?.Parameter is null || ParameterEscapes(context, operations)
                || !CallerToken(token.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                return false;
            }

            context = token.Parameter;
        }

        return true;
    }

    private static bool TechnicalInputsBound(IInvocationOperation call, IMethodSymbol rpc, IOperation[] operations)
    {
        IOperation Input(int index) => Unwrap(call.Arguments.Single(argument => argument.Parameter?.Ordinal == index).Value);
        bool ExactRequestProperty(int index, string member)
        {
            var value = Input(index);
            if (value is IInvocationOperation conversion && conversion.TargetMethod.Name == "ToGuid"
                && conversion.TargetMethod.ContainingType.ToDisplayString() == "DKH.Platform.Grpc.Common.Types.GuidValue"
                && conversion.Instance is not null)
            {
                value = Unwrap(conversion.Instance);
            }

            return value is IPropertyReferenceOperation { Instance: IParameterReferenceOperation reference } property
                && property.Property.Name == member
                && SymbolEqualityComparer.Default.Equals(reference.Parameter, rpc.Parameters[0]);
        }

        return call.TargetMethod.Name switch
        {
            "ImportAsync" => Input(3).ConstantValue is { HasValue: true, Value: null },
            "CheckAsync" => ExactRequestProperty(0, "ResourceType") && ExactRequestProperty(1, "ResourceId")
                && ExactRequestProperty(2, "Permission") && Input(3).ConstantValue is { HasValue: true, Value: null },
            "ListAsync" => ExactRequestProperty(0, "ResourceType") && ExactRequestProperty(1, "ResourceId")
                && ExactRequestProperty(2, "IncludeExpired"),
            "RevokeAsync" => ExactRequestProperty(0, "GrantId"),
            "GrantAsync" or "ListAllAsync" or "BulkGrantAsync" or "BulkRevokeAsync" =>
                FromRequest(Input(0), rpc.Parameters[0], operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)),
            "IsInRole" => Input(0) is IFieldReferenceOperation field
                && field.Field.Name == "SuperAdminRole"
                && field.Field.ContainingType.Name == "ResourceAccessConstants",
            _ => true,
        };
    }

    private static bool TechnicalResultBound(CustomerDispatchInventory.Located item, IInvocationOperation transportCall,
        string resultUse, IMethodSymbol rpc, IOperation[] operations)
    {
        var call = item.Call;
        bool StreamParameter(IOperation? value) => value is not null
            && Unwrap(value) is IParameterReferenceOperation parameter
            && rpc.Parameters.Contains(parameter.Parameter, SymbolEqualityComparer.Default);
        bool AwaitedChain() => AwaitedOrReturned(call) && item.ForwardingCalls.All(AwaitedOrReturned);
        bool ReceiverUsesResult(IInvocationOperation consumer)
        {
            var receiver = consumer.Instance is null ? null : Unwrap(consumer.Instance);
            return receiver is ILocalReferenceOperation local
                && LocalValues(local.Local, operations, out var values, out var escapes)
                && escapes.Length == 0 && values.Length == 1
                && ValueWalk(values[0]).Any(value => ReferenceEquals(value, call));
        }

        return resultUse switch
        {
            "reply" => AwaitedChain() && CompletesBeforeNormalExit(transportCall, operations[0])
                && ReachesReply(transportCall, [transportCall], operations),
            "await" => AwaitedChain() && CompletesBeforeNormalExit(transportCall, operations[0]),
            "await-optional-transfer" => AwaitedChain(),
            "stream-write" => StreamParameter(call.Instance) && AwaitedChain(),
            "stream-condition" => StreamParameter(call.Instance) && AwaitedChain()
                && operations.OfType<IWhileLoopOperation>().Any(loop => loop.Condition is not null
                    && ValueWalk(loop.Condition).Any(value => ReferenceEquals(value, call))),
            "stream-read" => operations.OfType<IForEachLoopOperation>().Any(loop => loop.IsAsynchronous
                && ValueWalk(loop.Collection).Any(value => ReferenceEquals(value, call))),
            "reader" => AwaitedChain() && operations.OfType<IInvocationOperation>().Any(consumer =>
                consumer.TargetMethod.Name == "ReadAsync" && IsTechnicalEffect(consumer.TargetMethod) && ReceiverUsesResult(consumer)),
            "profile" => AwaitedChain() && operations.OfType<IPropertyReferenceOperation>().Where(property => property.Property.Name == "Columns")
                .Any(property => property.Instance is ILocalReferenceOperation local
                    && LocalValues(local.Local, operations, out var values, out var escapes)
                    && escapes.Length == 0 && values.Length == 1
                    && ValueWalk(values[0]).Any(value => ReferenceEquals(value, call))),
            "role-fence" => item.ForwardingCalls.Length == 1
                && item.ForwardingCalls[0].TargetMethod.Name == "ValidateRoleGrantAllowed"
                && IsRoleRefusal(call),
            _ => false,
        };
    }

    private static bool IsRoleRefusal(IInvocationOperation call)
        => call.Parent is IUnaryOperation { OperatorKind: UnaryOperatorKind.Not } denied
            && denied.Parent is IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } condition
            && ValueWalk(condition.LeftOperand).OfType<IFieldReferenceOperation>().Any(field => field.Field.Name == "Role")
            && condition.Parent is IConditionalOperation refusal
            && ValueWalk(refusal.WhenTrue).OfType<IThrowOperation>().Any();

    private static bool IsReservedReply(IInvocationOperation call, IOperation root)
    {
        var returns = ValueWalk(root).OfType<IReturnOperation>().ToArray();
        return call.TargetMethod.Name == "FromResult" && call.TargetMethod.ContainingType.ToDisplayString() == "System.Threading.Tasks.Task"
            && returns is [{ ReturnedValue: { } value }] && ReferenceEquals(Unwrap(value), call)
            && Unwrap(call.Arguments.Single().Value) is IObjectCreationOperation { Initializer.Initializers.Length: 1 } reply
            && reply.Initializer.Initializers[0] is ISimpleAssignmentOperation { Target: IPropertyReferenceOperation property } assignment
            && property.Property.Name == "Success" && assignment.Value.ConstantValue is { HasValue: true, Value: false };
    }
}
