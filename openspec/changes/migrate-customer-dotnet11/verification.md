# Customer runtime verification

Source revisions are recorded in the [focused review](../../../docs/security-reviews/62-dotnet11.json) against 03990c3c74138a026f79c07964c2755dc88a85f8. Tests used SDK 11.0.101 on macOS ARM64.

## Passing checks

- `dotnet tool restore`, `dotnet restore DKH.CustomerService.slnx`, Release build with `--no-restore` and `dotnet format DKH.CustomerService.slnx --verify-no-changes --no-restore` exited 0. No build warnings or errors. API assets resolve JsonTranscoding and Bcl.Cryptography 11.0.1, EF Core 10.0.15 and Npgsql provider 10.0.4.
- MSBuild evaluation of TargetFramework, LangVersion and AnalysisLevel confirmed six projects at net11.0, 15.0 and 11.0-recommended and Contracts at net10.0, 14.0 and 10.0-recommended. The local Release pack with PackageVersion 1.13.0 contains lib/net10.0 only, matching the published client target. No changes to the client project, version or 38 protobuf files.
- `dotnet ef migrations has-pending-model-changes --project DKH.CustomerService.Infrastructure --startup-project DKH.CustomerService.Api --configuration Release --no-build` exited 0 with no drift. The real PostgreSQL fixtures passed, including 19 JournalPersistenceTests and 30 DeliveryContactPersistenceTests covering actual migrations.
- Five resource type cases passed, including rejection of case variants. Seven account metrics tests and two product collection privacy tests also passed. The import dictionary retains ordinal case-insensitive matching. The grant allowlist retains ordinal comparison. Compiler traversal collections retain Roslyn symbol equality. No assertions, transport roles or engine bytes were removed or relaxed.
- GitLab CI lint returned zero errors and warnings. The merged configuration includes the SDK override, native integration job and both required Customer evidence files. The temporary restore scripts match Infrastructure e46bbd3f3146f6dec8b7e94361af3b3e25510be3.

## Blocking result

`dotnet test DKH.CustomerService.slnx -c Release --no-build` exited 1. Of 667 tests, 625 passed and 42 failed with zero skips. Application passed 160/160. Integration passed 465/507. All failures were CustomerTransportBoundaryTests. The first failure is a DirectoryNotFoundException for `DKH.CustomerService.Application/bin/Release/net10.0/DKH.CustomerService.Application.dll`. The immutable SemanticCompilationFixture.cs.txt lines 963–971 resolve net10.0 and try to verify its PDB. Actual server outputs use net11.0. Neither compiler-evidence.json nor production-roles.json was produced.

The accepted engine manifest SHA256 is d06b84dae35eaf7aac0076f4543ad25cc2ea7f9cf2238cb7ce9e0d7941588658 from CommerceNetworkService 98bd8279. Its package admission also lists Common only through 1.2.5 while Customer restores 1.5.0. [Commerce !337](https://gitlab.xnata.com/gzdkh/services/DKH.CommerceNetworkService/-/merge_requests/337) targets SearchWorker. Customer requires its own canonical .NET 11 and Common 1.5.0 admission, retained net10.0 client references and an accepted AgentRules publisher manifest. Rebind through the owner workflow and rerun the entire suite and both artifact checks before qualification. Track image checks and delivery on [#62](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/62).
