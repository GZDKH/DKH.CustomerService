using DKH.CommerceNetworkService.IntegrationTests.Architecture;

namespace DKH.CustomerService.IntegrationTests.Architecture;

/// <summary>
/// Binds canonical engine source to Customer's actual compiler inputs.
/// Full qualification separately requires the accepted immutable publisher binding.
/// </summary>
internal static class CustomerBoundaryCompilation
{
    private static readonly Lazy<SemanticCompilationFixture> Production = new(() =>
    {
        var target = FindTarget();
        return SemanticCompilationFixture.CreateProduction(target, CompilerTargetAdmission.FromCurrentBuild(target));
    });

    internal static SemanticCompilationFixture Current => Production.Value;

    internal static CompilerOwnerTarget FindTarget()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            const string project = "DKH.CustomerService.Api/DKH.CustomerService.Api.csproj";
            if (File.Exists(Path.Combine(directory.FullName, project)))
            {
                var revision = CompilerTargetAdmission.ReadSourceEpoch(directory.FullName, "DKH.CustomerService");
                return new CompilerOwnerTarget("DKH.CustomerService", revision, directory.FullName,
                    project, "DKH.CustomerService.Api", TargetFramework: "net11.0");
            }
        }

        throw new InvalidOperationException("Customer owner root was not found for the actual test assembly.");
    }
}
