# Customer runtime verification

Source revisions are recorded in the [focused review](../../../docs/security-reviews/62-dotnet11.json) against 9abb35edd773dcfef643a0a1d9a9d98e5a54d8b0. Tests used SDK 11.0.101 on macOS ARM64.

## Passing checks

- `dotnet tool restore`, `dotnet restore DKH.CustomerService.slnx`, Release build with `--no-restore` and `dotnet format DKH.CustomerService.slnx --verify-no-changes --no-restore` exited 0. No build warnings or errors. API assets resolve JsonTranscoding and Bcl.Cryptography 11.0.1, EF Core 10.0.15 and Npgsql provider 10.0.4.
- MSBuild evaluation of TargetFramework, LangVersion and AnalysisLevel confirmed six projects at net11.0, 15.0 and 11.0-recommended and Contracts at net10.0, 14.0 and 10.0-recommended. The local Release pack with PackageVersion 1.13.0 contains lib/net10.0 only, matching the published client target. No changes to the client project, version or 38 protobuf files.
- `dotnet ef migrations has-pending-model-changes --project DKH.CustomerService.Infrastructure --startup-project DKH.CustomerService.Api --configuration Release --no-build` exited 0 with no drift. The real PostgreSQL fixtures passed, including 19 JournalPersistenceTests and 30 DeliveryContactPersistenceTests covering actual migrations.
- Five resource type cases passed, including rejection of case variants. Seven account metrics tests and two product collection privacy tests also passed. The import dictionary retains ordinal case-insensitive matching. The grant allowlist retains ordinal comparison. Compiler traversal collections retain Roslyn symbol equality. No assertions, transport roles or engine bytes were removed or relaxed.
- GitLab CI lint returned zero errors and warnings. The merged configuration includes the SDK override, native integration job and both required Customer evidence files. The temporary restore scripts match Infrastructure e46bbd3f3146f6dec8b7e94361af3b3e25510be3.

## Customer compiler evidence

On the original branch at ebbed724, 625 tests passed and 42 failed. The old engine from Commerce 98bd8279 required net10.0 server paths and admitted Common only through 1.2.5.

Customer main 9abb35ed includes the immutable bundle from [Commerce !337](https://gitlab.xnata.com/gzdkh/services/DKH.CommerceNetworkService/-/merge_requests/337) at 7b0d3d23. [AgentRules !1815](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/merge_requests/1815) published its binding in [protected main pipeline 61675](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/pipelines/61675). The manifest SHA-256 is 0e828998813144c6e69cb39c5e9556791d26174325193191cdf16ccf34720a67. The Customer test adapter explicitly requests net11.0. No test engine file differs from Customer main.

After integrating main, `dotnet test DKH.CustomerService.slnx -c Release --no-build` passed all 667 tests with zero skips. The 160 application and 507 integration cases include all 43 CustomerTransportBoundaryTests. The run produced fresh `compiler-evidence.json` and `production-roles.json` under `tests/DKH.CustomerService.IntegrationTests/obj/a71-customer57/`. Both identify the Customer API and net11.0. The compiler resolved SDK 11.0.101 and the roles report records the accepted binding and 88 operations.

[Customer #62](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/62) tracks the exact committed revision, repeated qualification, image, review, CI and runtime verification. The integration job must retain both files on the reviewed source and main.
