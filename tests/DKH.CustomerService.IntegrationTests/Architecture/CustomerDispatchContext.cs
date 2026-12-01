using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.CustomerService.IntegrationTests.Architecture;

/// <summary>Retains actual call-site values and generic substitutions across the reviewed owner helper path.</summary>
internal sealed class CustomerDispatchContext
{
    private readonly Dictionary<ISymbol, IOperation> _values;
    private readonly Dictionary<ISymbol, ITypeSymbol> _types;

    internal CustomerDispatchContext()
        : this(new Dictionary<ISymbol, IOperation>(SymbolEqualityComparer.Default),
            new Dictionary<ISymbol, ITypeSymbol>(SymbolEqualityComparer.Default))
    {
    }

    private CustomerDispatchContext(Dictionary<ISymbol, IOperation> values, Dictionary<ISymbol, ITypeSymbol> types)
    {
        _values = values;
        _types = types;
    }

    internal CustomerDispatchContext Follow(IInvocationOperation call)
    {
        if (call.TargetMethod.ContainingAssembly.Identity.Name != "DKH.CustomerService.Api"
            || call.TargetMethod.DeclaringSyntaxReferences.Length != 1)
        {
            throw new InvalidOperationException("Forwarded dispatch escaped the actual owner helper.");
        }

        var values = new Dictionary<ISymbol, IOperation>(_values, SymbolEqualityComparer.Default);
        foreach (var argument in call.Arguments)
        {
            var parameter = argument.Parameter ?? throw new InvalidOperationException("Helper argument has no parameter identity.");
            values[parameter.OriginalDefinition] = ResolveValue(argument.Value);
        }

        var types = new Dictionary<ISymbol, ITypeSymbol>(_types, SymbolEqualityComparer.Default);
        var declaration = call.TargetMethod.OriginalDefinition;
        for (var index = 0; index < declaration.TypeParameters.Length; index++)
        {
            types[declaration.TypeParameters[index].OriginalDefinition] = ResolveType(call.TargetMethod.TypeArguments[index]);
        }

        return new CustomerDispatchContext(values, types);
    }

    internal ITypeSymbol ResolveInputType(IOperation value)
        => ResolveType(ResolveValue(value).Type ?? throw new InvalidOperationException("Forwarded request type is unresolved."));

    internal ITypeSymbol ResolveType(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter && _types.TryGetValue(parameter.OriginalDefinition, out var actual))
        {
            return SymbolEqualityComparer.Default.Equals(actual, type) ? type : ResolveType(actual);
        }

        if (type is INamedTypeSymbol { IsGenericType: true } named)
        {
            var arguments = named.TypeArguments.Select(ResolveType).ToArray();
            if (!arguments.SequenceEqual(named.TypeArguments, SymbolEqualityComparer.Default))
            {
                return named.ConstructedFrom.Construct(arguments);
            }
        }

        return type;
    }

    internal IOperation ResolveValue(IOperation value)
    {
        var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        while (true)
        {
            if (value is IConversionOperation conversion)
            {
                value = conversion.Operand;
            }
            else if (value is IParameterReferenceOperation parameter
                && _values.TryGetValue(parameter.Parameter.OriginalDefinition, out var actual))
            {
                if (!visited.Add(parameter.Parameter.OriginalDefinition))
                {
                    throw new InvalidOperationException("Cyclic forwarded request identity.");
                }

                value = actual;
            }
            else
            {
                return value;
            }
        }
    }
}
