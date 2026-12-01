namespace DKH.CustomerService.IntegrationTests.Architecture;

internal sealed record CustomerDispatchEvidence(string Member, string RequestType, string ResultType, string CancellationSource);
