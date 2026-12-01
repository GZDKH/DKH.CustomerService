using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

/// <summary>Finite receiving protocol checks; forbidden business/storage analysis remains in the canonical engine.</summary>
internal static partial class CustomerDispatchBinding
{
    internal static CustomerDispatchEvidence[] VerifyAll(CSharpCompilation compilation, IMethodSymbol rpc,
        CustomerBoundaryOperation contract)
    {
        var actual = CustomerDispatchInventory.Discover(compilation, rpc);
        if (!contract.ApplicationDelegationRequired)
        {
            if (actual.Length != 0)
            {
                throw new InvalidOperationException("A technical disposition gained an undeclared Application dispatch: " + rpc);
            }

            return VerifyTechnicalCalls(compilation, rpc, contract);
        }

        if (string.IsNullOrWhiteSpace(contract.DispatchType) || string.IsNullOrWhiteSpace(contract.DispatchMethod)
            || string.IsNullOrWhiteSpace(contract.DispatchMemberId))
        {
            throw new InvalidOperationException("Reviewed exact Application dispatch binding is missing: " + rpc);
        }

        var expected = new[]
        {
            new CustomerBoundaryDispatch(contract.DispatchType, contract.DispatchMethod, contract.DispatchMemberId,
                contract.RequestTypes, contract.DispatchPath ?? [], contract.AcknowledgedResultType,
                contract.ResultUse, contract.AuthorizationSinkMemberId),
        }.Concat(contract.AdditionalDispatches ?? []).ToArray();
        if (actual.Length != expected.Length || expected.Any(binding => actual.Count(candidate =>
                candidate.DispatchType == binding.DispatchType && candidate.DispatchMethod == binding.DispatchMethod
                && candidate.DispatchMemberId == binding.DispatchMemberId
                && candidate.DispatchPath.SequenceEqual(binding.DispatchPath, StringComparer.Ordinal)
                && candidate.RequestTypes.Order(StringComparer.Ordinal).SequenceEqual(
                    binding.RequestTypes.Order(StringComparer.Ordinal), StringComparer.Ordinal)) != 1))
        {
            throw new InvalidOperationException("Application dispatch member/request/helper inventory changed: " + rpc);
        }

        var controls = actual.SelectMany(candidate => candidate.ControlInputs).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        if (!controls.SequenceEqual((contract.ControlInputs ?? []).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal), StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Reviewed operation control inputs changed: " + rpc);
        }

        return [.. expected.SelectMany(binding => Verify(compilation, rpc, contract with
        {
            DispatchType = binding.DispatchType,
            DispatchMethod = binding.DispatchMethod,
            DispatchMemberId = binding.DispatchMemberId,
            RequestTypes = binding.RequestTypes,
            DispatchPath = binding.DispatchPath,
            AcknowledgedResultType = binding.AcknowledgedResultType,
            ResultUse = binding.ResultUse,
            AuthorizationSinkMemberId = binding.AuthorizationSinkMemberId,
            AdditionalDispatches = null,
        }, expected))];
    }

    internal static CustomerDispatchEvidence[] Verify(CSharpCompilation compilation, IMethodSymbol rpc,
        CustomerBoundaryOperation contract, CustomerBoundaryDispatch[]? siblingBindings = null,
        CustomerDispatchContext? forwarding = null)
    {
        forwarding ??= new CustomerDispatchContext();
        if (!contract.ApplicationDelegationRequired)
        {
            return [];
        }

        siblingBindings ??=
        [
            new CustomerBoundaryDispatch(contract.DispatchType!, contract.DispatchMethod!, contract.DispatchMemberId ?? "",
                contract.RequestTypes, contract.DispatchPath ?? [], contract.AcknowledgedResultType,
                contract.ResultUse, contract.AuthorizationSinkMemberId),
            .. contract.AdditionalDispatches ?? [],
        ];
        if (contract.DispatchPath is { Length: > 0 })
        {
            var current = rpc;
            foreach (var declarationId in contract.DispatchPath)
            {
                var helper = DocumentationCommentId.GetFirstSymbolForDeclarationId(declarationId, compilation) as IMethodSymbol
                    ?? throw new InvalidOperationException("Missing exact transport helper: " + declarationId);
                VerifyHelperLink(compilation, current, helper, contract);
                var source = current.DeclaringSyntaxReferences.Single();
                var operation = compilation.GetSemanticModel(source.SyntaxTree).GetOperation(source.GetSyntax())!;
                var link = Walk(operation).OfType<IInvocationOperation>().Single(call =>
                    SymbolEqualityComparer.Default.Equals(call.TargetMethod.OriginalDefinition, helper.OriginalDefinition));
                forwarding = forwarding.Follow(link);
                current = helper;
            }

            return Verify(compilation, current, contract with { DispatchPath = [] }, siblingBindings, forwarding);
        }

        var expected = compilation.GetTypeByMetadataName(contract.DispatchType!)
            ?? throw new InvalidOperationException("Missing dispatch type: " + contract.DispatchType);
        var contextType = compilation.GetTypeByMetadataName("Grpc.Core.ServerCallContext")!;
        var context = rpc.Parameters.SingleOrDefault(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, contextType))
            ?? rpc.Parameters.Single(parameter => parameter.Type.ToDisplayString() == "System.Threading.CancellationToken");
        var requests = rpc.Parameters.Where(parameter => !SymbolEqualityComparer.Default.Equals(parameter, context)).ToArray();
        var syntax = rpc.DeclaringSyntaxReferences.Single();
        var root = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
        var operations = Walk(root).ToArray();
        bool BindingParameter(IOperation value) => Walk(value).OfType<IParameterReferenceOperation>().Any(parameter =>
            requests.Any(request => SymbolEqualityComparer.Default.Equals(parameter.Parameter, request))
            || SymbolEqualityComparer.Default.Equals(parameter.Parameter, context));
        if (operations.OfType<IAssignmentOperation>().Any(assignment => BindingParameter(assignment.Target))
            || operations.OfType<IIncrementOrDecrementOperation>().Any(increment => BindingParameter(increment.Target))
            || operations.OfType<IArgumentOperation>().Any(argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out
                && BindingParameter(argument.Value)))
        {
            throw new InvalidOperationException("RPC binding parameter was mutated or escaped by reference: " + rpc);
        }

        var calls = operations.OfType<IInvocationOperation>().ToArray();
        var admittedReplies = calls.Where(call => siblingBindings.Any(binding =>
        {
            var method = call.TargetMethod.OriginalDefinition;
            if (method.Name != binding.DispatchMethod
                || method.ContainingType.OriginalDefinition.ToDisplayString() != binding.DispatchType
                || binding.DispatchMemberId.Length != 0 && method.GetDocumentationCommentId() != binding.DispatchMemberId)
            {
                return false;
            }

            return binding.RequestTypes.Length == 0 || binding.RequestTypes.Any(name => SymbolEqualityComparer.Default.Equals(
                forwarding.ResolveInputType(call.Arguments.Single(argument => argument.Parameter?.Ordinal == 0).Value),
                compilation.GetTypeByMetadataName(name)));
        })).ToArray();
        if (contract.RequestTypes.Length != 0 && calls.Any(call => call.TargetMethod.Name == "Send"
            && SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, expected)
            && !admittedReplies.Contains(call)))
        {
            throw new InvalidOperationException("Undeclared Application request dispatch: " + rpc);
        }

        var requiredRequests = contract.RequestTypes.Length == 0 ? [""] : contract.RequestTypes;
        var evidence = new List<CustomerDispatchEvidence>();
        foreach (var requestName in requiredRequests)
        {
            var matches = calls.Where(call =>
            {
                var method = (call.TargetMethod.ReducedFrom ?? call.TargetMethod).OriginalDefinition;
                if (method.Name != contract.DispatchMethod
                    || !SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, expected))
                {
                    return false;
                }

                return requestName.Length == 0 || SymbolEqualityComparer.Default.Equals(
                    forwarding.ResolveInputType(call.Arguments.Single(argument => argument.Parameter?.Ordinal == 0).Value),
                    compilation.GetTypeByMetadataName(requestName));
            }).ToArray();
            if (matches.Length != 1)
            {
                throw new InvalidOperationException("Required typed dispatch must resolve exactly once: " + rpc + " / " + requestName);
            }

            var call = matches[0];
            if (requestName.Length == 0)
            {
                var declarations = expected.GetMembers(contract.DispatchMethod!).OfType<IMethodSymbol>()
                    .Where(method => contract.DispatchMemberId is null || method.GetDocumentationCommentId() == contract.DispatchMemberId).ToArray();
                if (declarations.Length != 1)
                {
                    throw new InvalidOperationException("Application member must resolve exactly once.");
                }

                var declaration = declarations.Single();
                if (expected.ContainingAssembly.Identity.Name != "DKH.CustomerService.Application"
                    || !SymbolEqualityComparer.Default.Equals(call.TargetMethod.OriginalDefinition, declaration))
                {
                    throw new InvalidOperationException("Application declaration binding changed.");
                }
            }
            else
            {
                var requestType = compilation.GetTypeByMetadataName(requestName)!;
                var response = requestType.AllInterfaces.SingleOrDefault(type => SymbolEqualityComparer.Default.Equals(
                    type.OriginalDefinition, compilation.GetTypeByMetadataName("MediatR.IRequest`1")));
                if (expected.ContainingAssembly.Identity.Name != "MediatR" || forwarding.ResolveType(call.TargetMethod.ReturnType) is not INamedTypeSymbol result
                    || (response is not null && (!SymbolEqualityComparer.Default.Equals(result.OriginalDefinition,
                            compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1"))
                        || !SymbolEqualityComparer.Default.Equals(result.TypeArguments.Single(), response.TypeArguments.Single())))
                    || (response is null && !SymbolEqualityComparer.Default.Equals(result,
                        compilation.GetTypeByMetadataName("System.Threading.Tasks.Task"))))
                {
                    throw new InvalidOperationException("MediatR request/result binding changed.");
                }
            }

            var token = call.Arguments.SingleOrDefault(argument => argument.Parameter?.Type.ToDisplayString() == "System.Threading.CancellationToken");
            if (token is null || !CallerToken(token.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                throw new InvalidOperationException("Dispatch lost the exact caller cancellation token: " + rpc);
            }

            foreach (var callback in call.Arguments.Where(argument => argument.Parameter?.Type.TypeKind == TypeKind.Delegate))
            {
                if (!ReviewedCallback(call, callback, context, operations))
                {
                    throw new InvalidOperationException("Dispatch replaced the reviewed caller callback: " + rpc);
                }
            }

            foreach (var argument in call.Arguments.Where(argument => argument != token && argument.Parameter?.Type.TypeKind != TypeKind.Delegate))
            {
                if (contract.ExactRequestMembers is { } exact)
                {
                    if (!exact.TryGetValue(argument.Parameter!.Name, out var member)
                        || !ExactRequestMember(argument, member, requests.Single(), rpc))
                    {
                        throw new InvalidOperationException("Dispatch replaced the exact caller request input (" + argument.Parameter.Name + "): " + rpc);
                    }

                    continue;
                }

                if (rpc.ContainingType.ToDisplayString() == "DKH.CustomerService.Api.Services.CustomerAccountGrpcService"
                    && new[] { argument }.Concat(Walk(argument.Value).OfType<IObjectCreationOperation>()
                        .SelectMany(creation => creation.Arguments)).Any(input => input.Parameter?.Type.ToDisplayString() is
                            "DKH.CustomerService.Application.CustomerAccounts.CustomerAccountIdentity"
                            or "DKH.CustomerService.Application.CustomerAccounts.VerifiedCustomerAccountIdentity"
                        && !ExactAccountActor(input.Value, rpc, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))))
                {
                    throw new InvalidOperationException("Dispatch replaced the authenticated Customer account identity: " + rpc);
                }

                if (!requests.Any(request => FromRequest(argument.Value, request, operations,
                        new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                    && !FromCaller(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
                    && !TrustedCallbackInput(argument.Value, context, operations)
                    && !(argument.Parameter?.Name == "storefrontId" && argument.Parameter.Type.ToDisplayString() == "System.Guid"
                        && StorefrontInput(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                    && !(contract.ControlInputs ?? []).Contains(ControlInput(call, argument), StringComparer.Ordinal))
                {
                    throw new InvalidOperationException("Dispatch replaced a caller request input (" + argument.Parameter?.Name + "): " + rpc);
                }
            }

            var awaited = false;
            for (var parent = call.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
                {
                    break;
                }

                if (parent is IAwaitOperation or IReturnOperation)
                {
                    awaited = true;
                    break;
                }
            }

            var resultType = forwarding.ResolveType(call.TargetMethod.ReturnType) as INamedTypeSymbol;
            var acknowledgement = contract.AcknowledgedResultType is not null;
            if (acknowledgement && (requestName.Length == 0
                || rpc.ReturnType is not INamedTypeSymbol reply
                || !SymbolEqualityComparer.Default.Equals(reply.OriginalDefinition,
                    compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1"))
                || !SymbolEqualityComparer.Default.Equals(reply.TypeArguments.Single(),
                    compilation.GetTypeByMetadataName("Google.Protobuf.WellKnownTypes.Empty"))
                || resultType is not { IsGenericType: true }
                || !SymbolEqualityComparer.Default.Equals(resultType.OriginalDefinition,
                    compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1"))
                || !SymbolEqualityComparer.Default.Equals(resultType.TypeArguments.Single(),
                    compilation.GetTypeByMetadataName(contract.AcknowledgedResultType!))))
            {
                throw new InvalidOperationException("Acknowledged dispatch result binding changed: " + rpc);
            }

            if (!awaited || !ScopedCompletion(call, operations) || !CompletesBeforeNormalExit(call, operations[0])
                || (resultType is { IsGenericType: true }
                && resultType.TypeArguments.Single().ToDisplayString() != "MediatR.Unit"
                && !acknowledgement && !(contract.ResultUse == "authorization"
                    ? ReachesAuthorization(call, operations, context, contract.AuthorizationSinkMemberId)
                    : contract.ExactRequestMembers is not null
                        ? ExactVerificationReply(call, operations)
                        : ReachesReply(call, admittedReplies, operations))))
            {
                throw new InvalidOperationException("Dispatch completion/result is discarded: " + rpc);
            }

            evidence.Add(new CustomerDispatchEvidence(call.TargetMethod.OriginalDefinition.GetDocumentationCommentId()!, requestName,
                forwarding.ResolveType(call.TargetMethod.ReturnType).ToDisplayString(), context.Name + ".CancellationToken"));
        }

        return [.. evidence];
    }

    private static bool ExactVerificationReply(IInvocationOperation dispatch, IOperation[] operations)
    {
        bool IsAliasAssignment(ILocalReferenceOperation reference)
        {
            IOperation use = reference;
            while (use.Parent is IConversionOperation)
            {
                use = use.Parent;
            }

            return use.Parent is IReturnOperation or IAwaitOperation or IVariableInitializerOperation
                or ISimpleAssignmentOperation { Target: ILocalReferenceOperation };
        }

        bool IsExact(IOperation value, HashSet<ISymbol> visited)
        {
            value = Unwrap(value);
            if (value is IAwaitOperation awaitOperation)
            {
                return IsExact(awaitOperation.Operation, visited);
            }

            return ReferenceEquals(value, dispatch)
                || value is ILocalReferenceOperation local && visited.Add(local.Local)
                    && LocalValues(local.Local, operations, out var written, out var escapes)
                    && escapes.Length == 0 && written.Length == 1 && IsExact(written[0], visited)
                    && operations.OfType<ILocalReferenceOperation>()
                        .Where(reference => SymbolEqualityComparer.Default.Equals(reference.Local, local.Local))
                        .All(IsAliasAssignment);
        }

        var returns = ValueWalk(operations[0]).OfType<IReturnOperation>().ToArray();
        return returns.Length != 0 && returns.All(result => result.ReturnedValue is not null
            && IsExact(result.ReturnedValue, new HashSet<ISymbol>(SymbolEqualityComparer.Default)));
    }

    private static bool ExactAccountActor(IOperation value, IMethodSymbol rpc, IParameterSymbol context,
        IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        if (value is IInvocationOperation { Arguments.Length: 1 } resolver
            && resolver.TargetMethod.Name is "ResolveIdentity" or "ResolveVerifiedIdentity"
            && SymbolEqualityComparer.Default.Equals(resolver.TargetMethod.ContainingType, rpc.ContainingType))
        {
            return IsCallerContext(resolver.Arguments[0].Value, context, operations,
                new HashSet<ISymbol>(SymbolEqualityComparer.Default)) && FromCaller(resolver, context, operations, visited);
        }

        return value is ILocalReferenceOperation local && visited.Add(local.Local)
            && LocalValues(local.Local, operations, out var written, out var escapes)
            && escapes.Length == 0 && written.Length == 1
            && ExactAccountActor(written[0], rpc, context, operations, visited);
    }

    private static bool CallerToken(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        if (context.Type.ToDisplayString() == "System.Threading.CancellationToken"
            && value is IParameterReferenceOperation exact
            && SymbolEqualityComparer.Default.Equals(exact.Parameter.OriginalDefinition, context.OriginalDefinition) && !ParameterEscapes(context, operations))
        {
            return true;
        }

        if (value is IPropertyReferenceOperation property && property.Property.Name == "CancellationToken"
            && property.Property.ContainingType.ToDisplayString() == "Grpc.Core.ServerCallContext"
            && Unwrap(property.Instance!) is IParameterReferenceOperation parameter
            && SymbolEqualityComparer.Default.Equals(parameter.Parameter, context))
        {
            return true;
        }

        if (value is IPropertyReferenceOperation linked && linked.Property.Name == "Token"
            && linked.Instance is not null && LinkedCallerSource(linked, context, operations))
        {
            return true;
        }

        if (value is not ILocalReferenceOperation local || !visited.Add(local.Local)
            || !LocalValues(local.Local, operations, out var values, out var outCalls) || outCalls.Length != 0)
        {
            return false;
        }

        return values.Length != 0 && values.All(item => CallerToken(item, context, operations,
            new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)));
    }

    private static bool LinkedCallerSource(IPropertyReferenceOperation token, IParameterSymbol context, IOperation[] operations)
    {
        var actualToken = context.Type.ToDisplayString() == "System.Threading.CancellationToken"
            ? context.Type : ((INamedTypeSymbol)context.Type).GetMembers("CancellationToken").OfType<IPropertySymbol>().SingleOrDefault()?.Type;
        var sourceType = actualToken?.ContainingAssembly.GetTypeByMetadataName("System.Threading.CancellationTokenSource");
        if (sourceType is null || !SymbolEqualityComparer.Default.Equals(token.Property.ContainingType, sourceType)
            || !SymbolEqualityComparer.Default.Equals(token.Type, actualToken)
            || Unwrap(token.Instance!) is not ILocalReferenceOperation local
            || !LocalValues(local.Local, operations, out var values, out var outCalls)
            || values.Length != 1 || outCalls.Length != 0
            || Unwrap(values[0]) is not IInvocationOperation factory
            || factory.TargetMethod.Name != "CreateLinkedTokenSource" || !factory.TargetMethod.IsStatic
            || !SymbolEqualityComparer.Default.Equals(factory.TargetMethod.ContainingType, sourceType)
            || !SymbolEqualityComparer.Default.Equals(factory.Type, sourceType)
            || factory.Arguments.Length != 2 || factory.Arguments.Any(argument =>
                !SymbolEqualityComparer.Default.Equals(argument.Parameter?.Type, actualToken)))
        {
            return false;
        }

        bool Caller(IOperation input) => CallerToken(input, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
        bool Abort(IOperation input) => RequestAbort(input, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
        if (!(Caller(factory.Arguments[0].Value) && Abort(factory.Arguments[1].Value)
            || Abort(factory.Arguments[0].Value) && Caller(factory.Arguments[1].Value)))
        {
            return false;
        }

        // The owned source can expose its token, shorten/cancel its lifetime, or dispose it.
        // Resetting, assigning, aliasing or handing the mutable source elsewhere is not a caller-token proof.
        return operations.OfType<ILocalReferenceOperation>()
            .Where(reference => SymbolEqualityComparer.Default.Equals(reference.Local, local.Local))
            .All(reference => reference.Parent is IPropertyReferenceOperation property
                    && property.Property.Name == "Token" && SymbolEqualityComparer.Default.Equals(property.Property.ContainingType, sourceType)
                || reference.Parent is IInvocationOperation call
                    && SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, sourceType)
                    && call.TargetMethod.Name is "CancelAfter" or "Cancel" or "Dispose");
    }

    private static bool RequestAbort(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        if (value is IPropertyReferenceOperation property && property.Property.Name == "RequestAborted"
            && property.Property.ContainingType.ToDisplayString() == "Microsoft.AspNetCore.Http.HttpContext"
            && property.Property.ContainingAssembly.Identity.Name == "Microsoft.AspNetCore.Http.Abstractions"
            && property.Instance is not null)
        {
            if (operations.OfType<IAssignmentOperation>().Any(assignment => Walk(assignment.Target)
                .OfType<IPropertyReferenceOperation>().Any(target =>
                    SymbolEqualityComparer.Default.Equals(target.Property, property.Property))))
            {
                return false;
            }

            return CallerHttpContext(property.Instance, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
        }

        return value is ILocalReferenceOperation local && visited.Add(local.Local)
            && LocalValues(local.Local, operations, out var values, out var outCalls) && outCalls.Length == 0
            && values.Length != 0 && values.All(item => RequestAbort(item, context, operations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)));
    }

    private static bool CallerHttpContext(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        if (value is IInvocationOperation call && call.TargetMethod.Name == "GetHttpContext"
            && call.TargetMethod.ContainingAssembly.Identity.Name == "Grpc.AspNetCore.Server")
        {
            return call.Arguments.Any(argument => IsCallerContext(argument.Value, context, operations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                || call.Instance is not null && IsCallerContext(call.Instance, context, operations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default));
        }

        return value is ILocalReferenceOperation local && visited.Add(local.Local)
            && LocalValues(local.Local, operations, out var values, out var outCalls) && outCalls.Length == 0
            && values.Length != 0 && values.All(item => CallerHttpContext(item, context, operations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)));
    }

    private static bool ExactRequestMember(IArgumentOperation argument, string expectedMember,
        IParameterSymbol request, IMethodSymbol rpc)
    {
        var value = Unwrap(argument.Value);
        if (argument.Parameter?.Name == "storefrontId")
        {
            if (value is not IInvocationOperation { Arguments.Length: 1 } call
                || call.TargetMethod.Name != "ResolveStorefrontId"
                || !SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, rpc.ContainingType))
            {
                return false;
            }

            value = Unwrap(call.Arguments[0].Value);
        }

        return value is IPropertyReferenceOperation { Instance: { } receiver } property
            && property.Property.Name == expectedMember
            && SymbolEqualityComparer.Default.Equals(property.Property.ContainingType, request.Type)
            && Unwrap(receiver) is IParameterReferenceOperation parameter
            && SymbolEqualityComparer.Default.Equals(parameter.Parameter, request);
    }

    private static bool FromRequest(IOperation value, IParameterSymbol request, IOperation[] operations, HashSet<ISymbol> visited)
    {
        foreach (var operation in Walk(value))
        {
            if (operation is IParameterReferenceOperation parameter && SymbolEqualityComparer.Default.Equals(parameter.Parameter, request))
            {
                return true;
            }

            if (operation is not ILocalReferenceOperation local || !visited.Add(local.Local)
                || !LocalValues(local.Local, operations, out var values, out var outCalls))
            {
                continue;
            }

            bool Derived(IOperation item) => FromRequest(item, request, operations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default));
            if (values.Length + outCalls.Length != 0 && values.All(Derived) && outCalls.All(call =>
                (call.TargetMethod.ContainingType.ToDisplayString() == "System.Guid" && call.TargetMethod.Name == "TryParse")
                && call.Arguments.Where(argument => argument.Parameter?.RefKind != RefKind.Out).Any(argument => Derived(argument.Value))))
            {
                return true;
            }
        }

        return false;
    }

    private static bool LocalValues(ILocalSymbol local, IOperation[] operations, out IOperation[] values,
        out IInvocationOperation[] outCalls)
    {
        bool IsLocal(IOperation value) => Unwrap(value) is ILocalReferenceOperation reference
            && SymbolEqualityComparer.Default.Equals(reference.Local, local);
        values = [.. operations.OfType<IVariableDeclaratorOperation>()
            .Where(declaration => SymbolEqualityComparer.Default.Equals(declaration.Symbol, local) && declaration.Initializer is not null)
            .Select(declaration => declaration.Initializer!.Value),
            .. operations.OfType<ISimpleAssignmentOperation>().Where(assignment => IsLocal(assignment.Target)).Select(assignment => assignment.Value)];
        var escapes = operations.OfType<IArgumentOperation>().Where(argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out
            && Walk(argument.Value).OfType<ILocalReferenceOperation>().Any(reference => SymbolEqualityComparer.Default.Equals(reference.Local, local))).ToArray();
        outCalls = [.. escapes.Where(argument => argument.Parameter?.RefKind == RefKind.Out && argument.Parent is IInvocationOperation)
            .Select(argument => (IInvocationOperation)argument.Parent!)];
        return !operations.OfType<ICompoundAssignmentOperation>().Any(assignment => IsLocal(assignment.Target))
            && !operations.OfType<IIncrementOrDecrementOperation>().Any(increment => IsLocal(increment.Target))
            && !operations.OfType<IDeconstructionAssignmentOperation>().Any(assignment => Walk(assignment.Target)
                .OfType<ILocalReferenceOperation>().Any(reference => SymbolEqualityComparer.Default.Equals(reference.Local, local)))
            && escapes.All(argument => argument.Parameter?.RefKind == RefKind.Out && argument.Parent is IInvocationOperation);
    }

    private static bool ReachesReply(IInvocationOperation dispatch, IInvocationOperation[] admittedReplies, IOperation[] operations)
    {
        var root = operations[0];
        var scope = EnclosingCallable(dispatch, root);
        if (ReferenceEquals(scope, root))
        {
            return ReachesScopedReturn(dispatch, admittedReplies, operations, scope, root);
        }

        return TryRootWrapper(scope, root, out var wrapper)
            && ReachesScopedReturn(dispatch, admittedReplies, operations, scope, root)
            && ReachesScopedReturn(wrapper!, [wrapper!], operations, root, root);
    }

    private static bool ScopedCompletion(IInvocationOperation dispatch, IOperation[] operations)
    {
        var root = operations[0];
        var scope = EnclosingCallable(dispatch, root);
        return ReferenceEquals(scope, root) || (TryRootWrapper(scope, root, out var wrapper)
            && (wrapper!.TargetMethod.ReturnType.ToDisplayString() == "System.Threading.Tasks.Task"
                ? AwaitedOrReturned(wrapper) && ReferenceEquals(EnclosingCallable(wrapper, root), root)
                : ReachesScopedReturn(wrapper, [wrapper], operations, root, root)));
    }

    private static bool TryRootWrapper(IOperation scope, IOperation root, out IInvocationOperation? wrapper)
    {
        wrapper = null;
        if (scope is not IAnonymousFunctionOperation)
        {
            return false;
        }

        IOperation? parent = scope.Parent;
        while (parent is IDelegateCreationOperation or IConversionOperation)
        {
            parent = parent.Parent;
        }

        if (parent is not IArgumentOperation { Parameter: { } parameter, Parent: IInvocationOperation candidate }
            || candidate.TargetMethod.ContainingAssembly.Identity.Name != "DKH.CustomerService.Api"
            || candidate.TargetMethod.DeclaringSyntaxReferences.Length != 1
            || !ReferenceEquals(EnclosingCallable(candidate, root), root))
        {
            return false;
        }

        var compilation = root.SemanticModel!.Compilation;
        if (!CallbackReturned(compilation, candidate.TargetMethod, parameter,
                new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
        {
            return false;
        }

        // Admission proves execution of this actual callback, rather than admitting
        // every lambda passed to a method with a familiar name.
        wrapper = candidate;
        return true;
    }

    private static bool CallbackReturned(Compilation compilation, IMethodSymbol method, IParameterSymbol parameter,
        HashSet<ISymbol> visited)
    {
        if (!visited.Add(method.OriginalDefinition) || method.DeclaringSyntaxReferences.Length != 1)
        {
            return false;
        }

        var syntax = method.DeclaringSyntaxReferences.Single();
        var body = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
        var operations = ValueWalk(body).ToArray();
        bool Exact(IOperation value) => Unwrap(value) is IParameterReferenceOperation reference
            && SymbolEqualityComparer.Default.Equals(reference.Parameter.OriginalDefinition, parameter.OriginalDefinition);
        if (ParameterEscapes(parameter, operations))
        {
            return false;
        }

        var consumers = operations.OfType<IInvocationOperation>().Where(call =>
            call.TargetMethod.MethodKind == MethodKind.DelegateInvoke && call.Instance is not null && Exact(call.Instance)
            || call.Arguments.Any(argument => Exact(argument.Value))).ToArray();
        if (consumers.Length != 1)
        {
            return false;
        }

        var consumer = consumers.Single();
        if (!(method.ReturnType.ToDisplayString() == "System.Threading.Tasks.Task"
                ? AwaitedOrReturned(consumer) && ReferenceEquals(EnclosingCallable(consumer, body), body)
                : ReachesScopedReturn(consumer, [consumer], operations, body, body)))
        {
            return false;
        }

        if (consumer.TargetMethod.MethodKind == MethodKind.DelegateInvoke)
        {
            return true;
        }

        var forwarded = consumer.Arguments.Where(argument => Exact(argument.Value)).ToArray();
        return forwarded.Length == 1 && forwarded.Single().Parameter?.Type.TypeKind == TypeKind.Delegate
            && consumer.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api"
            && CallbackReturned(compilation, consumer.TargetMethod, forwarded.Single().Parameter!, visited);
    }

    private static IOperation EnclosingCallable(IOperation operation, IOperation root)
    {
        for (var parent = operation.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return parent;
            }
        }

        return root;
    }

    private static bool ReachesScopedReturn(IInvocationOperation dispatch, IInvocationOperation[] admittedReplies,
        IOperation[] allOperations, IOperation scope, IOperation root, IArgumentOperation? authorizationResource = null)
    {
        var operations = allOperations.Where(operation => ReferenceEquals(EnclosingCallable(operation, root), scope)).ToArray();
        var returns = operations.OfType<IReturnOperation>().Where(operation => operation.ReturnedValue is not null).ToArray();
        var tainted = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        bool SuppliesReply(IOperation value, bool includeCalls)
        {
            if (value is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return false;
            }

            if (value is IConditionalOperation conditional)
            {
                return conditional.WhenFalse is not null
                    && SuppliesReply(conditional.WhenTrue, includeCalls)
                    && SuppliesReply(conditional.WhenFalse, includeCalls);
            }

            if (value is ICoalesceOperation coalesce)
            {
                return SuppliesReply(coalesce.Value, includeCalls) && SuppliesReply(coalesce.WhenNull, includeCalls);
            }

            if (value is IInvocationOperation call)
            {
                if (includeCalls && admittedReplies.Contains(call))
                {
                    return true;
                }

                if (call.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api")
                {
                    return MapperReturnsInput(call, input => SuppliesReply(input, includeCalls),
                        new HashSet<ISymbol>(SymbolEqualityComparer.Default));
                }
            }

            return value is ILocalReferenceOperation local && tainted.Contains(local.Local)
                || value.ChildOperations.Any(child => SuppliesReply(child, includeCalls));
        }

        bool ReadsTainted(IOperation value) => SuppliesReply(value, includeCalls: false);
        bool DerivedResult(IOperation value) => SuppliesReply(value, includeCalls: true);
        ILocalSymbol? PropertyOwner(IPropertyReferenceOperation property)
        {
            if (property.Instance is not null && Unwrap(property.Instance) is ILocalReferenceOperation local)
            {
                return local.Local;
            }

            if (property.Instance is not IInstanceReferenceOperation
                || property.Parent?.Parent is not IObjectOrCollectionInitializerOperation initializer
                || initializer.Parent is not IObjectCreationOperation creation
                || creation.Parent is not IVariableInitializerOperation variable
                || variable.Parent is not IVariableDeclaratorOperation declaration)
            {
                return null;
            }

            return declaration.Symbol;
        }

        bool Stable(ILocalSymbol local) => LocalValues(local, operations, out var values, out var escapes) && escapes.Length == 0
            && values.All(value => DerivedResult(value)
                || (value.Parent is IVariableInitializerOperation && Unwrap(value) is IObjectCreationOperation))
            && operations.OfType<ISimpleAssignmentOperation>()
                .Where(assignment => assignment.Target is IPropertyReferenceOperation property
                    && SymbolEqualityComparer.Default.Equals(PropertyOwner(property), local))
                .GroupBy(assignment => ((IPropertyReferenceOperation)assignment.Target).Property, SymbolEqualityComparer.Default)
                .All(writes => !writes.Any(write => DerivedResult(write.Value)) || writes.All(write => DerivedResult(write.Value)));
        foreach (var declaration in operations.OfType<IVariableDeclaratorOperation>().Where(declaration =>
                     declaration.Initializer is not null && Walk(declaration.Initializer).Any(value => ReferenceEquals(value, dispatch))))
        {
            if (Stable(declaration.Symbol))
            {
                tainted.Add(declaration.Symbol);
            }
        }

        foreach (var assignment in operations.OfType<ISimpleAssignmentOperation>().Where(assignment =>
                     assignment.Target is ILocalReferenceOperation && Walk(assignment.Value).Any(value => ReferenceEquals(value, dispatch))))
        {
            var local = ((ILocalReferenceOperation)assignment.Target).Local;
            if (Stable(local))
            {
                tainted.Add(local);
            }
        }

        int previous;
        do
        {
            previous = tainted.Count;
            foreach (var declaration in operations.OfType<IVariableDeclaratorOperation>().Where(declaration =>
                         declaration.Initializer is not null && ReadsTainted(declaration.Initializer)))
            {
                if (Stable(declaration.Symbol))
                {
                    tainted.Add(declaration.Symbol);
                }
            }

            foreach (var pattern in operations.OfType<IIsPatternOperation>().Where(pattern => ReadsTainted(pattern.Value)))
            {
                foreach (var declaration in Walk(pattern.Pattern))
                {
                    var symbol = declaration switch
                    {
                        IDeclarationPatternOperation declared => declared.DeclaredSymbol,
                        IRecursivePatternOperation recursive => recursive.DeclaredSymbol,
                        _ => null,
                    };
                    if (symbol is ILocalSymbol local && Stable(local))
                    {
                        tainted.Add(local);
                    }
                }
            }

            foreach (var assignment in operations.OfType<ISimpleAssignmentOperation>().Where(assignment =>
                         assignment.Target is IPropertyReferenceOperation && DerivedResult(assignment.Value)))
            {
                var property = (IPropertyReferenceOperation)assignment.Target;
                if (property.Instance is not null)
                {
                    foreach (var receiver in Walk(property.Instance).OfType<ILocalReferenceOperation>())
                    {
                        if (Stable(receiver.Local))
                        {
                            tainted.Add(receiver.Local);
                        }
                    }
                }
            }

            foreach (var call in operations.OfType<IInvocationOperation>().Where(call => call.Instance is not null
                         && call.Arguments.Any(argument => ReadsTainted(argument.Value))))
            {
                foreach (var receiver in Walk(call.Instance!).OfType<ILocalReferenceOperation>())
                {
                    if (Stable(receiver.Local))
                    {
                        tainted.Add(receiver.Local);
                    }
                }
            }
        } while (tainted.Count != previous);

        return authorizationResource is not null
            ? DerivedResult(authorizationResource.Value)
            : returns.Length != 0 && returns.All(operation => DerivedResult(operation.ReturnedValue!));
    }

    private static bool MapperReturnsInput(IInvocationOperation call, Func<IOperation, bool> supplies,
        HashSet<ISymbol> visiting)
    {
        var declaration = call.TargetMethod.OriginalDefinition;
        if (!visiting.Add(declaration) || declaration.DeclaringSyntaxReferences is not [var source]
            || call.SemanticModel?.Compilation is not { } compilation)
        {
            return false;
        }

        var inputs = call.Arguments.Where(argument => supplies(argument.Value))
            .Select(argument => argument.Parameter!.OriginalDefinition).ToHashSet(SymbolEqualityComparer.Default);
        var body = compilation.GetSemanticModel(source.SyntaxTree).GetOperation(source.GetSyntax());
        if (inputs.Count == 0 || body is null)
        {
            return false;
        }

        IOperation[] operations = [.. ValueWalk(body)];
        bool Maps(IOperation value, HashSet<ISymbol> values)
        {
            value = Unwrap(value);
            return value switch
            {
                IParameterReferenceOperation parameter => inputs.Contains(parameter.Parameter.OriginalDefinition),
                ILocalReferenceOperation local => values.Add(local.Local)
                    && LocalValues(local.Local, operations, out var written, out var escapes) && escapes.Length == 0
                    && (written.Length != 0 && written.All(item => Maps(item, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default)))
                        || written is [IObjectCreationOperation] && operations.OfType<ISimpleAssignmentOperation>()
                            .Any(assignment => assignment.Target is IPropertyReferenceOperation { Instance: ILocalReferenceOperation owner }
                                && SymbolEqualityComparer.Default.Equals(owner.Local, local.Local)
                                && Maps(assignment.Value, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default)))),
                IConditionalOperation conditional => conditional.WhenFalse is not null
                    && Maps(conditional.WhenTrue, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default))
                    && Maps(conditional.WhenFalse, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default)),
                IInvocationOperation nested when nested.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api"
                    => MapperReturnsInput(nested, input => Maps(input, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default)),
                        new HashSet<ISymbol>(visiting, SymbolEqualityComparer.Default)),
                _ => value.ChildOperations.Any(child => Maps(child, new HashSet<ISymbol>(values, SymbolEqualityComparer.Default))),
            };
        }

        var returns = operations.OfType<IReturnOperation>().ToArray();
        return returns.Length != 0 && returns.All(result => result.ReturnedValue is not null
            && Maps(result.ReturnedValue, new HashSet<ISymbol>(SymbolEqualityComparer.Default)));
    }

    private static IEnumerable<IOperation> ValueWalk(IOperation root)
    {
        yield return root;
        if (root is IAnonymousFunctionOperation or ILocalFunctionOperation)
        {
            yield break;
        }

        foreach (var child in root.ChildOperations)
        {
            foreach (var operation in ValueWalk(child))
            {
                yield return operation;
            }
        }
    }

    private static IOperation Unwrap(IOperation value)
    {
        while (value is IConversionOperation conversion)
        {
            value = conversion.Operand;
        }

        return value;
    }

    private static IEnumerable<IOperation> Walk(IOperation root)
    {
        yield return root;
        foreach (var child in root.ChildOperations)
        {
            foreach (var operation in Walk(child))
            {
                yield return operation;
            }
        }
    }
    private static bool AwaitedOrReturned(IOperation call)
    {
        for (var parent = call.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return false;
            }

            if (parent is IAwaitOperation or IReturnOperation)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ReachesAuthorization(IInvocationOperation dispatch, IOperation[] operations,
        IParameterSymbol context, string? sinkMember)
    {
        const string expected = "M:DKH.Platform.Authorization.ResourceAccess.IResourceAccessChecker.RequireAsync(System.String,System.Guid,DKH.Platform.Authorization.ResourceAccess.ResourceAccessPermissions,System.Collections.Generic.IReadOnlyDictionary{System.String,System.Guid},System.Threading.CancellationToken)";
        if (sinkMember != expected)
        {
            return false;
        }

        var sinks = operations.OfType<IInvocationOperation>().Where(call => call.TargetMethod.OriginalDefinition.GetDocumentationCommentId() == expected
            && call.TargetMethod.ContainingAssembly.Identity.Name == "DKH.Platform.Authorization.ResourceAccess.Abstractions").ToArray();
        if (sinks.Length != 1)
        {
            return false;
        }

        var sink = sinks.Single();
        var resource = sink.Arguments.Single(argument => argument.Parameter?.Ordinal == 0).Value.ConstantValue;
        var id = sink.Arguments.Single(argument => argument.Parameter?.Ordinal == 1);
        var permission = Unwrap(sink.Arguments.Single(argument => argument.Parameter?.Ordinal == 2).Value);
        var token = sink.Arguments.Single(argument => argument.Parameter?.Type.ToDisplayString() == "System.Threading.CancellationToken");
        return resource is { HasValue: true, Value: "customer" }
            && permission is IFieldReferenceOperation field
            && field.Field.GetDocumentationCommentId() == "F:DKH.Platform.Authorization.ResourceAccess.ResourceAccessPermissions.Update"
            && AwaitedOrReturned(sink) && ScopedCompletion(sink, operations)
            && CallerToken(token.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
            && ReachesScopedReturn(dispatch, [dispatch], operations, operations[0], operations[0], id);
    }

    private static void VerifyHelperLink(CSharpCompilation compilation, IMethodSymbol caller, IMethodSymbol helper,
        CustomerBoundaryOperation contract)
    {
        if (helper.ContainingAssembly.Identity.Name != "DKH.CustomerService.Api" || helper.DeclaringSyntaxReferences.Length != 1)
        {
            throw new InvalidOperationException("Helper escaped the actual owner source.");
        }

        var syntax = caller.DeclaringSyntaxReferences.Single();
        var root = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
        var operations = Walk(root).ToArray();
        var matches = operations.OfType<IInvocationOperation>().Where(call =>
            SymbolEqualityComparer.Default.Equals(call.TargetMethod.OriginalDefinition, helper.OriginalDefinition)).ToArray();
        if (matches.Length != 1 || !AwaitedOrReturned(matches.Single()) || !ScopedCompletion(matches.Single(), operations)
            || matches.Single().TargetMethod.ReturnType is INamedTypeSymbol { IsGenericType: true }
                && !ReachesReply(matches.Single(), matches, operations))
        {
            throw new InvalidOperationException("Transport helper completion/result is discarded or ambiguous.");
        }

        var context = caller.Parameters.SingleOrDefault(parameter => parameter.Type.ToDisplayString() == "Grpc.Core.ServerCallContext")
            ?? caller.Parameters.Single(parameter => parameter.Type.ToDisplayString() == "System.Threading.CancellationToken");
        var inputs = caller.Parameters.Where(parameter => !SymbolEqualityComparer.Default.Equals(parameter, context)).ToArray();
        foreach (var argument in matches.Single().Arguments)
        {
            if (argument.Parameter?.Type.ToDisplayString() == "Grpc.Core.ServerCallContext")
            {
                if (!IsCallerContext(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                {
                    throw new InvalidOperationException("Transport helper replaced the caller context.");
                }
            }
            else if (argument.Parameter?.Type.ToDisplayString() == "System.Threading.CancellationToken")
            {
                if (!CallerToken(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                {
                    throw new InvalidOperationException("Transport helper replaced the caller cancellation token.");
                }
            }
            else if (argument.Parameter?.Type.TypeKind != TypeKind.Delegate
                && !inputs.Any(input => FromRequest(argument.Value, input, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                && !FromCaller(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
                && !(contract.ControlInputs ?? []).Contains(ControlInput(matches.Single(), argument), StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Transport helper replaced a caller request input (" + argument.Parameter?.Name + ": " + argument.Value.Syntax + ").");
            }
        }
    }

    internal static string ControlInput(IInvocationOperation call, IArgumentOperation argument)
    {
        var value = Unwrap(argument.Value);
        var identity = argument.ArgumentKind == ArgumentKind.DefaultValue && argument.Parameter?.HasExplicitDefaultValue == true
            ? argument.Parameter.Type.ToDisplayString() + ":" + JsonSerializer.Serialize(argument.Parameter.ExplicitDefaultValue)
            : value is IFieldReferenceOperation field && field.Field.ContainingType.TypeKind == TypeKind.Enum
                ? field.Field.GetDocumentationCommentId()
                : value.ConstantValue.HasValue ? value.Type?.ToDisplayString() + ":" + JsonSerializer.Serialize(value.ConstantValue.Value) : null;
        return identity is null ? "" : call.TargetMethod.OriginalDefinition.GetDocumentationCommentId()
            + ":" + argument.Parameter!.Ordinal + ":" + identity;
    }

    private static bool ParameterEscapes(IParameterSymbol parameter, IOperation[] operations)
    {
        bool References(IOperation value) => Walk(value).OfType<IParameterReferenceOperation>()
            .Any(reference => SymbolEqualityComparer.Default.Equals(reference.Parameter.OriginalDefinition, parameter.OriginalDefinition));
        return operations.OfType<IAssignmentOperation>().Any(assignment => References(assignment.Target))
            || operations.OfType<IIncrementOrDecrementOperation>().Any(increment => References(increment.Target))
            || operations.OfType<IArgumentOperation>().Any(argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out
                && References(argument.Value));
    }

    private static bool IsCallerContext(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        if (value is IParameterReferenceOperation parameter)
        {
            return SymbolEqualityComparer.Default.Equals(parameter.Parameter.OriginalDefinition, context.OriginalDefinition) && !ParameterEscapes(context, operations);
        }

        return value is ILocalReferenceOperation local && visited.Add(local.Local)
            && LocalValues(local.Local, operations, out var values, out var outCalls) && outCalls.Length == 0
            && values.Length != 0 && values.All(item => IsCallerContext(item, context, operations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)));
    }

    private static bool FromCaller(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
        => CallerDerived(value, context, operations, visited, new HashSet<ISymbol>(SymbolEqualityComparer.Default));

    private static bool CallerDerived(IOperation value, IParameterSymbol context, IOperation[] operations,
        HashSet<ISymbol> visited, HashSet<ISymbol> trustedParameters)
    {
        value = Unwrap(value);
        if (value is IParameterReferenceOperation parameter)
        {
            return trustedParameters.Contains(parameter.Parameter.OriginalDefinition)
                && !ParameterEscapes(parameter.Parameter, operations);
        }

        if (value is IPropertyReferenceOperation property)
        {
            if (property.Property.Name == "TokenValidUntil"
                && property.Property.ContainingType.ToDisplayString() == "DKH.CustomerService.Api.NotificationRecipients.NotificationRecipientCaller"
                && property.Property.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api"
                && property.Instance is not null
                && NotificationCaller(property.Instance, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                return true;
            }

            if (property.Property.Name == "UserId"
                && property.Property.ContainingType.ToDisplayString() == "DKH.Platform.Identity.IPlatformCurrentUser"
                && property.Property.ContainingAssembly.Identity.Name == "DKH.Platform.Identity")
            {
                return true;
            }

            if (property.Property.Name == "User"
                && property.Property.ContainingType.ToDisplayString() == "Microsoft.AspNetCore.Http.HttpContext"
                && property.Instance is IInvocationOperation httpContext
                && httpContext.TargetMethod.Name == "GetHttpContext"
                && httpContext.TargetMethod.ContainingAssembly.Identity.Name == "Grpc.AspNetCore.Server"
                && (httpContext.Arguments.Any(argument => IsCallerContext(argument.Value, context, operations,
                        new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                    || httpContext.Instance is not null && IsCallerContext(httpContext.Instance, context, operations,
                        new HashSet<ISymbol>(SymbolEqualityComparer.Default))))
            {
                return true;
            }
        }

        if (value is ILocalReferenceOperation local)
        {
            return visited.Add(local.Local) && LocalValues(local.Local, operations, out var values, out var outCalls)
                && outCalls.Length == 0 && values.Length != 0
                && values.All(item => CallerDerived(item, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters));
        }

        if (value is IInvocationOperation call && call.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api")
        {
            if (call.TargetMethod.IsStatic && call.TargetMethod.Name == "Require"
                && call.TargetMethod.ContainingType.ToDisplayString() == "DKH.CustomerService.Api.Journal.CustomerJournalPrincipal"
                && call.Arguments.Length == 2
                && CallerHttpContext(call.Arguments[0].Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                return true;
            }

            if (call.TargetMethod.DeclaringSyntaxReferences.Length != 1 || !visited.Add(call.TargetMethod.OriginalDefinition))
            {
                return false;
            }

            var seeds = call.Arguments.Where(argument => CallerDerived(argument.Value, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters))
                .Select(argument => (ISymbol)argument.Parameter!.OriginalDefinition)
                .ToHashSet(SymbolEqualityComparer.Default);
            var forwardedContext = call.Arguments.Where(argument => argument.Parameter?.Type.ToDisplayString() == "Grpc.Core.ServerCallContext"
                    && IsCallerContext(argument.Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
                .Select(argument => argument.Parameter!).SingleOrDefault();
            if (seeds.Count == 0 && forwardedContext is null)
            {
                return false;
            }

            var syntax = call.TargetMethod.DeclaringSyntaxReferences.Single();
            var compilation = operations[0].SemanticModel!.Compilation;
            var body = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
            if (body is ILocalFunctionOperation localFunction)
            {
                body = localFunction.Body ?? throw new InvalidOperationException("Owned local helper body is unresolved.");
            }

            var helperOperations = Walk(body).ToArray();
            var returns = ValueWalk(body).OfType<IReturnOperation>().Where(item => item.ReturnedValue is not null).ToArray();
            return returns.Length != 0 && returns.All(item => CallerDerived(item.ReturnedValue!, forwardedContext ?? context, helperOperations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), seeds));
        }

        // A predicate selects a value; it does not supply that value's identity.
        // Both possible result values must retain authenticated provenance.
        if (value is IConditionalOperation conditional)
        {
            return conditional.WhenFalse is not null
                && CallerDerived(conditional.WhenTrue, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters)
                && CallerDerived(conditional.WhenFalse, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters);
        }

        if (value is ICoalesceOperation coalesce)
        {
            return CallerDerived(coalesce.Value, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters)
                && CallerDerived(coalesce.WhenNull, context, operations,
                    new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters);
        }

        // Request metadata and a bare ServerCallContext are not trusted identity.
        // Only actual authenticated principal/current-user roots above may flow
        // through transformations; owned helpers must genuinely return that data.
        return value.ChildOperations.Any(child => CallerDerived(child, context, operations,
            new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), trustedParameters));
    }

    // Scope metadata is deliberately separate from authenticated actor provenance.
    private static bool StorefrontInput(IOperation value, IParameterSymbol context, IOperation[] operations, HashSet<ISymbol> visited)
    {
        value = Unwrap(value);
        bool Derived(IOperation input) => StorefrontInput(input, context, operations,
            new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default));
        if (value is IPropertyReferenceOperation property)
        {
            var scope = operations[0].SemanticModel!.Compilation.GetTypeByMetadataName("DKH.Platform.MultiTenancy.IPlatformStorefrontContext");
            if (scope is not null && property.Property.Name == "StorefrontId"
                && SymbolEqualityComparer.Default.Equals(property.Property.ContainingType, scope)
                && property.Instance is not null && Unwrap(property.Instance) is IParameterReferenceOperation injected
                && SymbolEqualityComparer.Default.Equals(injected.Parameter.Type, scope)
                && injected.Parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
                && constructor.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api")
            {
                return true;
            }

            if (property.Property.Name == "RequestHeaders" && property.Instance is not null
                && property.Property.ContainingType.ToDisplayString() == "Grpc.Core.ServerCallContext")
            {
                return IsCallerContext(property.Instance, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
            }
        }

        if (value is ILocalReferenceOperation local && visited.Add(local.Local))
        {
            if (LocalValues(local.Local, operations, out var values, out var outCalls)
                && values.Length + outCalls.Length != 0 && values.All(Derived)
                && outCalls.All(call => call.TargetMethod.ContainingType.ToDisplayString() == "System.Guid"
                    && call.TargetMethod.Name == "TryParse" && call.Arguments.Any(argument => Derived(argument.Value))))
            {
                return true;
            }

            return operations.OfType<IIsPatternOperation>().Any(pattern => Derived(pattern.Value)
                && Walk(pattern.Pattern).Any(declaration => SymbolEqualityComparer.Default.Equals(declaration switch
                {
                    IDeclarationPatternOperation declared => declared.DeclaredSymbol,
                    IRecursivePatternOperation recursive => recursive.DeclaredSymbol,
                    _ => null,
                }, local.Local)));
        }

        if (value is IConditionalOperation conditional)
        {
            return (Unwrap(conditional.WhenTrue) is IThrowOperation || Derived(conditional.WhenTrue))
                && conditional.WhenFalse is not null && (Unwrap(conditional.WhenFalse) is IThrowOperation || Derived(conditional.WhenFalse));
        }

        if (value is IInvocationOperation call && call.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api")
        {
            var forwarded = call.Arguments.SingleOrDefault(argument => argument.Parameter?.Type.ToDisplayString() == "Grpc.Core.ServerCallContext");
            if (forwarded is null || !IsCallerContext(forwarded.Value, context, operations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default)) || !visited.Add(call.TargetMethod.OriginalDefinition)
                || call.TargetMethod.DeclaringSyntaxReferences.Length != 1)
            {
                return false;
            }

            var syntax = call.TargetMethod.DeclaringSyntaxReferences.Single();
            var body = operations[0].SemanticModel!.Compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
            var nested = Walk(body).ToArray();
            var returns = ValueWalk(body).OfType<IReturnOperation>().Where(item => item.ReturnedValue is not null).ToArray();
            return returns.Length != 0 && returns.All(item => StorefrontInput(item.ReturnedValue!, forwarded.Parameter!, nested,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default)));
        }

        return value.ChildOperations.Any(Derived);
    }

    private static bool NotificationCaller(IOperation value, IParameterSymbol context, IOperation[] operations,
        HashSet<ISymbol> visited, ILocalSymbol? capturedHttp = null)
    {
        value = Unwrap(value);
        if (value is IInvocationOperation call)
        {
            return call.TargetMethod.IsStatic && call.TargetMethod.Name == "Require"
                && call.TargetMethod.ContainingType.ToDisplayString() == "DKH.CustomerService.Api.NotificationRecipients.NotificationRecipientCaller"
                && call.TargetMethod.ContainingAssembly.Identity.Name == "DKH.CustomerService.Api"
                && call.Arguments.Length == 3
                && CallerHttpContext(call.Arguments[0].Value, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
                && (capturedHttp is null || Unwrap(call.Arguments[0].Value) is ILocalReferenceOperation original
                    && SymbolEqualityComparer.Default.Equals(original.Local, capturedHttp));
        }

        return value is ILocalReferenceOperation local && visited.Add(local.Local)
            && LocalValues(local.Local, operations, out var values, out var outCalls) && outCalls.Length == 0
            && values.Length == 1 && values.All(item => NotificationCaller(item, context, operations,
                new HashSet<ISymbol>(visited, SymbolEqualityComparer.Default), capturedHttp));
    }

    private static bool ReviewedCallback(IInvocationOperation dispatch, IArgumentOperation callback,
        IParameterSymbol context, IOperation[] operations)
    {
        if (Unwrap(callback.Value) is not IDelegateCreationOperation creation)
        {
            return false;
        }

        var owner = dispatch.TargetMethod.ContainingType.ToDisplayString();
        if (owner == "DKH.CustomerService.Application.CustomerAccounts.CustomerStorefrontMembership"
            && creation.Target is IAnonymousFunctionOperation scope)
        {
            var returns = ValueWalk(scope.Body).OfType<IReturnOperation>().ToArray();
            return returns is [{ ReturnedValue: IInvocationOperation resolver }]
                && resolver.TargetMethod.Name == "RequireStorefrontId"
                && resolver.TargetMethod.ContainingType.ToDisplayString() == "DKH.CustomerService.Api.Services.CustomerAccountGrpcService"
                && IsCallerContext(resolver.Arguments.Single().Value, context, operations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default));
        }

        if (owner != "DKH.CustomerService.Application.NotificationRecipients.CurrentNotificationRecipient"
            || creation.Target is not IMethodReferenceOperation reference)
        {
            return false;
        }

        var local = operations.OfType<ILocalFunctionOperation>()
            .SingleOrDefault(function => SymbolEqualityComparer.Default.Equals(function.Symbol, reference.Method));
        if (local?.Body is not { } body || local.Symbol.Parameters is not [var token])
        {
            return false;
        }

        var returnsFromFence = ValueWalk(body).OfType<IReturnOperation>().ToArray();
        return returnsFromFence is [{ ReturnedValue: IInvocationOperation guard }]
            && guard.TargetMethod.Name == "RequireCurrent"
            && guard.Instance is not null
            && CallerToken(guard.Arguments.Single().Value, token, [.. Walk(body)], new HashSet<ISymbol>(SymbolEqualityComparer.Default))
            && body.Operations.FirstOrDefault() is IConditionalOperation refusal
            && refusal.Condition is IUnaryOperation { OperatorKind: UnaryOperatorKind.Not, Operand: IInvocationOperation same }
            && same.TargetMethod.Name == "ReferenceEquals" && same.TargetMethod.ContainingType.SpecialType == SpecialType.System_Object
            && Unwrap(same.Arguments[0].Value) is IInvocationOperation currentHttp
            && CallerHttpContext(currentHttp, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default))
            && Unwrap(same.Arguments[1].Value) is ILocalReferenceOperation originalHttp
            && NotificationCaller(guard.Instance, context, operations, new HashSet<ISymbol>(SymbolEqualityComparer.Default), originalHttp.Local)
            && ValueWalk(refusal.WhenTrue).OfType<IThrowOperation>().Any();
    }

    private static bool TrustedCallbackInput(IOperation value, IParameterSymbol context, IOperation[] operations)
    {
        var root = operations[0];
        foreach (var parameter in Walk(value).OfType<IParameterReferenceOperation>())
        {
            var scope = EnclosingCallable(parameter, root);
            if (scope is not IAnonymousFunctionOperation callback || !TryRootWrapper(scope, root, out var wrapper))
            {
                continue;
            }

            var actualContext = wrapper!.Arguments.SingleOrDefault(argument => argument.Parameter?.Type.ToDisplayString() == "Grpc.Core.ServerCallContext");
            if (actualContext is null || !IsCallerContext(actualContext.Value, context, operations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                continue;
            }

            var syntax = wrapper.TargetMethod.DeclaringSyntaxReferences.Single();
            var helper = root.SemanticModel!.Compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax.GetSyntax())!;
            var helperOperations = Walk(helper).ToArray();
            var callbackArgument = wrapper.Arguments.Single(argument => Walk(argument.Value).Any(item => ReferenceEquals(item, callback)));
            var invocation = helperOperations.OfType<IInvocationOperation>().Single(call => call.TargetMethod.MethodKind == MethodKind.DelegateInvoke
                && Unwrap(call.Instance!) is IParameterReferenceOperation input
                && SymbolEqualityComparer.Default.Equals(input.Parameter.OriginalDefinition, callbackArgument.Parameter!.OriginalDefinition));
            var helperContext = wrapper.TargetMethod.Parameters.Single(input => input.Type.ToDisplayString() == "Grpc.Core.ServerCallContext");
            if (parameter.Parameter.Ordinal < invocation.Arguments.Length
                && FromCaller(invocation.Arguments[parameter.Parameter.Ordinal].Value, helperContext, helperOperations,
                    new HashSet<ISymbol>(SymbolEqualityComparer.Default)))
            {
                return true;
            }
        }

        return false;
    }
}
