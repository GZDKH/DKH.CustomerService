# DKH.CustomerService

Customer profile, addresses, and wishlist management microservice for Telegram Mini App storefronts. Handles profiles, delivery addresses, wishlists, preferences, contact verification, and GDPR compliance.

- **Framework**: .NET 11 / C# 15
- **Architecture**: Clean Architecture + CQRS (MediatR)
- **Transport**: gRPC (6 services, ~30 methods)
- **Database**: PostgreSQL (EF Core 10)

## Generated client

DKH.CustomerService.Contracts 2.0.0 requires .NET 11. Upgrade callers before
changing their package version. The wire API remains unchanged. Like 1.13.0, the
package contains the generated client and its XML documentation. Keep the
24 active protobuf sources in the repository. Compare them with the base
commit and check the generated descriptors against the previous client.
Do not publish raw schema files.

The repository builds the local Contracts project as 1.0.0 for compiler
verification. Release packaging passes the version from
`DKH.CustomerService.Contracts/version.json` as both `Version` and
`PackageVersion` to the Contracts pack command only. Run the complete
integration suite before delivery. It must produce both `compiler-evidence.json`
and `production-roles.json` in the integration project's `obj/a71-customer57`.

## Documentation

- [Architecture Docs (EN)](https://github.com/GZDKH/DKH.Architecture/blob/main/en/services/backend/customer-service-index.md)
- [Architecture Docs (RU)](https://github.com/GZDKH/DKH.Architecture/blob/main/ru/services/backend/customer-service-index.md)
- [Local Docs](./docs/README.md)

## Quick Start

Use SDK 11.0.101, an authenticated GZDKH NuGet source and Docker for PostgreSQL tests. The Infrastructure template and `.config/dotnet-tools.json` both select EF CLI 11.0.1. Keep the existing EF Core and PostgreSQL provider versions together until their upgrade is qualified. The API container runs ASP.NET Core 11.0.1.

```bash
# Restore and build
dotnet tool restore
dotnet restore
dotnet build -c Release

# Run tests
dotnet format --verify-no-changes --no-restore
dotnet test -c Release --no-build

# Start PostgreSQL
docker compose up -d dkh.customerservice-db

# Apply migrations
dotnet ef database update \
  --project DKH.CustomerService.Infrastructure \
  --startup-project DKH.CustomerService.Api

# Run the service
dotnet run --project DKH.CustomerService.Api
```

## Merge request checks

The shared [.NET profile](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/blob/ffca73b6fe45f387b2bf96de9390ef06959732d9/docs/en/infrastructure/dotnet-test-impact.md) checks changed C# files on narrow MRs.
Architecture tests inspect compiler evidence from other projects. The test output alone cannot provide that evidence. The native job always runs the full suite for compiler receipts. Unit selection still applies in build-test. Shared build inputs retain full coverage.

### CI-only main pushes

When only the root CI configuration and approved evidence change, the
shared guard checks the diff and omits release jobs. Application changes
retain the usual release process.

## Docker packaging and native checks

The CI v2 service profile reads the shared package helpers from a digest-pinned
Infrastructure image. Local Docker builds require registry read access. The
runtime image copies stable dependencies first and application files last.

The native job builds integration targets in parallel with the MR unit job.
A71 requires each referenced project’s DLL, PDB and reference assembly.
The shared test archive does not include those files, so this service disables
archive transfer and checks both compiler evidence files on protected main.
