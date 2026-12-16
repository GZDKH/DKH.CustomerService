## Why

[CustomerService #62](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/62) implements the runtime migration under [Infrastructure #173](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/issues/173) and the servicing versions from [#175](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/issues/175).

## What Changes

Discovery decision — extend the existing server and client build. At 03990c3c74138a026f79c07964c2755dc88a85f8, project.props targets .NET 10 for all seven projects. Directory.Build.props sets C# 14. The API, AppDbContext, platform gRPC packages and customer transport tests already own the required behavior. Preserve the [published client](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/packages/30983) and its 38 protobuf definitions.

The [claim](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/62#note_155958) records build/173-customer-dotnet11-01a26b66 in net11-173-customer-01a26b66/DKH.CustomerService. The branch incorporates Customer main 9abb35ed, including OpenSpec 2.4.0, the accepted test engine and the updated Platform and test dependencies.

## Capabilities

### New Capabilities

- `customer-runtime` — server upgrade retaining client and compiler evidence requirements.

### Modified Capabilities

None.

## Impact

Only DKH.CustomerService changes. No release of Contracts, schema migrations, privacy operations, identity provider changes or production role changes. The immutable test engine belongs to CommerceNetworkService and its publisher to AgentRules.
