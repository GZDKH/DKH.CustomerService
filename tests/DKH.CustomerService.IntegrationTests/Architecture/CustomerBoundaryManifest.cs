namespace DKH.CustomerService.IntegrationTests.Architecture;

internal sealed record CustomerBoundaryManifest(string SourceBaseline, CustomerBoundaryOperation[] Operations);
