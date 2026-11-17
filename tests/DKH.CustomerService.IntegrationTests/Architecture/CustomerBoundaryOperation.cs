namespace DKH.CustomerService.IntegrationTests.Architecture;

internal sealed record CustomerBoundaryOperation(string Transport, string Method,
    bool ApplicationDelegationRequired, string Disposition, string? DispatchType, string? DispatchMethod,
    string[] RequestTypes, string? AcknowledgedResultType = null, string? DispatchMemberId = null,
    string[]? DispatchPath = null, string[]? ControlInputs = null,
    CustomerBoundaryDispatch[]? AdditionalDispatches = null, string? ResultUse = null,
    string? AuthorizationSinkMemberId = null);

internal sealed record CustomerBoundaryDispatch(string DispatchType, string DispatchMethod,
    string DispatchMemberId, string[] RequestTypes, string[] DispatchPath,
    string? AcknowledgedResultType = null, string? ResultUse = null,
    string? AuthorizationSinkMemberId = null);
