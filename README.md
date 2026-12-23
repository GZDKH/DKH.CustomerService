# DKH.CustomerService

Customer profile, addresses, and wishlist management microservice for Telegram Mini App storefronts. Handles profiles, delivery addresses, wishlists, preferences, contact verification, and GDPR compliance.

- **Framework**: .NET 11 / C# 15 (Contracts remains on .NET 10 / C# 14)
- **Architecture**: Clean Architecture + CQRS (MediatR)
- **Transport**: gRPC (6 services, ~30 methods)
- **Database**: PostgreSQL (EF Core 10)

## Documentation

- [Architecture Docs (EN)](https://github.com/GZDKH/DKH.Architecture/blob/main/en/services/backend/customer-service-index.md)
- [Architecture Docs (RU)](https://github.com/GZDKH/DKH.Architecture/blob/main/ru/services/backend/customer-service-index.md)
- [Local Docs](./docs/README.md)

## Quick Start

Use SDK 11.0.101, an authenticated GZDKH NuGet source and Docker for PostgreSQL tests. Keep `DKH_DOTNET_EF_VERSION` in the CI job template `.dotnet-build` aligned with `dotnet-ef` in `.config/dotnet-tools.json` when updating EF Core. The API container runs ASP.NET Core 11.0.1.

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
