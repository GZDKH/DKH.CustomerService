# DKH.CustomerService

Customer profile, addresses, and wishlist management microservice for Telegram Mini App storefronts. Handles profiles, delivery addresses, wishlists, preferences, contact verification, and GDPR compliance.

- **Framework**: .NET 11 / C# 15
- **Architecture**: Clean Architecture + CQRS (MediatR)
- **Transport**: gRPC (6 services, ~30 methods)
- **Database**: PostgreSQL (EF Core 10)

## Generated client

DKH.CustomerService.Contracts 2.0.0 requires .NET 11. Upgrade callers before
changing their package version. The wire API remains unchanged. The package
includes all 24 protobuf inputs used to generate the client.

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

Use SDK 11.0.101, an authenticated GZDKH NuGet source and Docker for PostgreSQL tests. The Infrastructure template and `.config/dotnet-tools.json` both select EF CLI 11.0.0. Keep the existing EF Core and PostgreSQL provider versions together until their upgrade is qualified. The API container runs ASP.NET Core 11.0.1.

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
